using UnityEngine;

public static class DirectionUtility
{
    const float AngleStep = Mathf.PI / 4;
    
    public static Vector2 SnapToEight(Vector2 rawVector)
    {
        if (rawVector == Vector2.zero) return Vector2.zero;
        
        float rawAngle = Mathf.Atan2(rawVector.y, rawVector.x);
        float targetAngle = Mathf.Round(rawAngle / AngleStep) * AngleStep;
        
        return new Vector2(Mathf.Cos(targetAngle), Mathf.Sin(targetAngle));
    }
}
