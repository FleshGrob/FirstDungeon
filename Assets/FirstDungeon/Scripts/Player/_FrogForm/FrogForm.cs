
using System.Collections;
using System.Collections.Generic;
using FirstDungeon.Scripts.Managers;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;

public class FrogForm : MonoBehaviour
{
    enum HookingState
    {
        Idle,
        Hooking,
        Flying,
        Pulling
    }
    
    [SerializeField] Sprite _frogSprite;
    
    [Header("Hook")]
    [SerializeField] GameObject _frogTongue;
    [SerializeField] LayerMask _includedLayers;
    [SerializeField] float _hookingTime;
    [SerializeField] float _hookRange;
    [SerializeField] float _flyingSpeed;
    [SerializeField] float _pullingSpeed;
    [SerializeField] float _flyingOffset;
    [SerializeField] float _pullingOffset;
    
    [Header("Punches")]
    [SerializeField] GameObject _firstPunchPrefab;
    [SerializeField] GameObject _secondPunchPrefab;
    [SerializeField] float _spawnOffset;
    [SerializeField] float _verticalOffset;
    [SerializeField] float _punchCooldown;
    [SerializeField] float _punchSeriesCooldown;
    [SerializeField] float _seriesActivityTime;
    
    float _punchTimer;
    float _seriesActivityTimer;
    float _tongueLength;
    Vector2 _anchorPosition;
    
    Rigidbody2D _rb;
    SpriteRenderer _sR;
    SpriteRenderer _tongueSr;
    Sprite _originalSprite;
    
    public bool IsFlying => _currentState == HookingState.Flying;
    HookingState _currentState;
    Coroutine _hookingRoutine;
    Pullable _pullable;
    Transform _targetTransform;
    GameObject _punch;
    
    Vector2 Direction => Player.Instance.Movement.Facing;
    Vector2 PunchSpawnPosition => (Vector2)Player.Instance.Transform.position + new Vector2(0, -_verticalOffset) + Direction * _spawnOffset;
    
    
    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sR  = GetComponent<SpriteRenderer>();
        _originalSprite = _sR.sprite;
        _tongueSr = _frogTongue.GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        InputManager.Instance.OnShootKeyPressed += Attack;
        InputManager.Instance.OnShapeshiftKeyPressed += ShapeshiftKey;
        InputManager.Instance.OnAbilityKeyPressed += HookShot;
        Player.Instance.State.OnStunned += StopHooking;
    }

    void FixedUpdate()
    {
        _punchTimer -= Time.fixedDeltaTime;
        _seriesActivityTimer -= Time.fixedDeltaTime;
    }

    void LateUpdate()
    {
        if (_currentState == HookingState.Flying)
        {
            float distance = Vector2.Distance(Player.Instance.Transform.position, _anchorPosition);
            _tongueSr.size = new Vector2(_tongueSr.size.x, distance);
        }
        else _tongueSr.size = new Vector2(_tongueSr.size.x, _tongueLength);
        
        if (_punch != null) _punch.transform.position = PunchSpawnPosition;
    }

    void OnDestroy()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnShootKeyPressed -= Attack;
            InputManager.Instance.OnShapeshiftKeyPressed -= ShapeshiftKey;
            InputManager.Instance.OnAbilityKeyPressed -= HookShot;
        }
        
        if (Player.Instance != null) Player.Instance.State.OnStunned -= StopHooking;
    }

    void ShapeshiftKey()
    {
        if (!Player.Instance.State.CanDo(PlayerState.PlayerAction.Shapeshift)) return;
        
        Player.Instance.State.ChangeForm();
        ChangeSprite();
    }

    void ChangeSprite()
    {
        _sR.sprite = _sR.sprite == _originalSprite  ? _frogSprite : _originalSprite;
    }

    void Attack()
    {
        if (!Player.Instance.State.CanDo(PlayerState.PlayerAction.Attack)) return;
        
        if (_punchTimer > 0) return;
        if (_seriesActivityTimer > 0)
        {
            _punch = Instantiate(_secondPunchPrefab, PunchSpawnPosition, Quaternion.FromToRotation(Vector2.up, Direction));
            _punchTimer = _punchSeriesCooldown;
            _seriesActivityTimer = 0;
            return;
        }
        
        _punch = Instantiate(_firstPunchPrefab, PunchSpawnPosition, Quaternion.FromToRotation(Vector2.up, Direction));
        _punchTimer = _punchCooldown;
        _seriesActivityTimer = _seriesActivityTime;
        
    }

    void HookShot()
    {
        if (Player.Instance.State.CanDo(PlayerState.PlayerAction.HookShot)) _hookingRoutine = StartCoroutine(HookingRoutine());
    }
    
    IEnumerator HookingRoutine()
    {
        InputManager.Instance.BlockGameplay();
        _currentState = HookingState.Hooking;
        
        float progress = 0;
        float length = 0;
        float distance = _hookRange;
        
        RaycastHit2D hookHit;
        HookAnchor hookAnchor = null;
        float previousDistance = 0;
        
        while (_currentState == HookingState.Hooking && length < _hookRange)
        {
            progress += Time.fixedDeltaTime /_hookingTime;
            progress = Mathf.Clamp01(progress);
            length = progress * _hookRange;
            
            _tongueLength = length;
            
            hookHit = Physics2D.Raycast(_rb.position, Player.Instance.Movement.Facing, length, _includedLayers);
            
            RaycastHit2D[] hookHits = Physics2D.RaycastAll(_rb.position, Player.Instance.Movement.Facing, length, _includedLayers);
            
            
            
            if (hookHit.collider != null)
            {
                _pullable = hookHit.collider.GetComponent<Pullable>();
                hookAnchor = hookHit.collider.GetComponent<HookAnchor>();
            }
            
            if (hookAnchor != null)
            {
                _currentState = HookingState.Flying;
                _anchorPosition = hookHit.point;
            }
            
            if (_pullable != null)
            {
                _currentState = HookingState.Pulling;
                _targetTransform  = _pullable.PullTransform;
                _pullable.Pull(_rb.position, _pullingSpeed, _pullingOffset);
            }
            
            yield return new WaitForFixedUpdate();
        }

        Player.Instance.State.GetInAir(true);
        
        while (_currentState == HookingState.Flying && distance > _flyingOffset)
        {
            distance = Vector2.Distance(_rb.position, _anchorPosition);
            
            if (distance == previousDistance)
            {
                StopHooking();
                yield break;
            }
            
            Vector2 newPosition = Vector2.MoveTowards(_rb.position, _anchorPosition, _flyingSpeed * Time.fixedDeltaTime);
        
            _rb.MovePosition(newPosition);
            
            previousDistance = distance;
            
            yield return new WaitForFixedUpdate();
        }
        
        Player.Instance.State.GetInAir(false);

        while (_currentState == HookingState.Pulling && distance > _pullingOffset)
        {
            if (_targetTransform == null)
            {
                StopHooking(); 
                yield break;
            }
            
            Vector2 target = _targetTransform.position;
            
            distance = Vector2.Distance(_rb.position, target);
            
            if (distance == previousDistance)
            {
                StopHooking();
                yield break;
            }

            _tongueLength = distance;
            
            previousDistance = distance;
            
            yield return new WaitForFixedUpdate();
        }
        
        while (_currentState == HookingState.Hooking && length > 0)
        {
            progress -= Time.fixedDeltaTime / _hookingTime;
            progress = Mathf.Clamp01(progress);
            length = progress * _hookRange;
            
            _tongueLength  = length;
            
            yield return new WaitForFixedUpdate();
        }
        
        InputManager.Instance.UnBlockGameplay();

        _tongueLength = 0;
        _currentState = HookingState.Idle;
        _targetTransform  = null;
        _pullable  = null;
        _hookingRoutine  = null;
    }

    public void StopHooking()
    {
        if (_currentState == HookingState.Idle) return;
        
        StopCoroutine(_hookingRoutine);
        InputManager.Instance.UnBlockGameplay();
        
        if (_currentState == HookingState.Flying) Player.Instance.State.GetInAir(false);
        if (_targetTransform != null) _pullable.CancelPulling();
        
        _targetTransform  = null;
        _pullable = null;
        _hookingRoutine  = null;
        _tongueLength = 0;
        _currentState = HookingState.Idle;
    }
}
