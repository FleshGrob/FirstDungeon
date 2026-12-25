using System.Collections;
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
        Pulling,
        Retracting
    }
    
    [SerializeField] Sprite _frogSprite;
    
    [Header("Hook")]
    [SerializeField] GameObject _frogTongue;
    [SerializeField] GameObject _ramHitBox;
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
    [SerializeField] float _punchDuration;
    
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

        GameObject prefab;

        if (_seriesActivityTimer > 0)
        {
            prefab = _secondPunchPrefab;
            _punchTimer = _punchSeriesCooldown;
            _seriesActivityTimer = 0;
        }
        else
        {
            prefab = _firstPunchPrefab;
            _punchTimer = _punchCooldown;
            _seriesActivityTimer = _seriesActivityTime;
        }

        _punch = Instantiate(prefab, PunchSpawnPosition, Quaternion.FromToRotation(Vector2.up, Direction));
        Destroy(_punch.gameObject, _punchDuration);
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
        
        float previousDistance = 0;
        
        while (_currentState == HookingState.Hooking && length < _hookRange)
        {
            progress += Time.fixedDeltaTime /_hookingTime;
            progress = Mathf.Clamp01(progress);
            length = progress * _hookRange;
            
            _tongueLength = length;
            
            RaycastHit2D[] hookHits = Physics2D.RaycastAll(_rb.position, Player.Instance.Movement.Facing, length, _includedLayers);

            foreach (RaycastHit2D hit in hookHits)
            {
                
                if (hit.collider.TryGetComponent(out HookPassThrough _)) continue;

                if (hit.collider.TryGetComponent(out _pullable))
                {
                    _currentState = HookingState.Pulling;
                    _targetTransform  = _pullable.PullTransform;
                    _pullable.Pull(_rb.position, _pullingSpeed, _pullingOffset);
                    break;
                }

                if (hit.collider.TryGetComponent(out HookAnchor _))
                {
                    _currentState = HookingState.Flying;
                    _anchorPosition = hit.point;
                    break;
                }

                _currentState = HookingState.Retracting;
                break;
            }
            
            yield return new WaitForFixedUpdate();
        }
        
        if (_currentState == HookingState.Hooking) _currentState = HookingState.Retracting;

        Player.Instance.State.GetInAir(true);
        
        if (_currentState == HookingState.Flying) _ramHitBox.SetActive(true);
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
        
        _ramHitBox.SetActive(false);
        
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
        
        while (_currentState == HookingState.Retracting && length > 0)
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
        
        _ramHitBox.SetActive(false);
        _targetTransform  = null;
        _pullable = null;
        _hookingRoutine  = null;
        _tongueLength = 0;
        _currentState = HookingState.Idle;
    }
}
