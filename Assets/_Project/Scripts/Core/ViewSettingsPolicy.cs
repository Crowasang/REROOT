using UnityEngine;

// 마우스 감도·시야각·밝기 설정의 범위와 기본값(순수).
public static class ViewSettingsPolicy
{
    // 감도는 CoopSettings.LookSensitivity에 곱하는 배수다.
    public const float MIN_SENSITIVITY = 0.1f;
    public const float MAX_SENSITIVITY = 3f;
    public const float DEFAULT_SENSITIVITY = 1f;
    // 위아래 시야각(도). 더 넓히면 1인칭 팔의 끝이 보이고 그릴 나무가 크게 늘어난다.
    public const float MIN_FOV = 55f;
    public const float MAX_FOV = 90f;
    public const float DEFAULT_FOV = 70f;
    public const float MIN_BRIGHTNESS = 0.5f;
    public const float MAX_BRIGHTNESS = 1.5f;
    public const float DEFAULT_BRIGHTNESS = 1f;

    private const float STEP = 0.05f;

    public static float Sensitivity(float _value) => Mathf.Clamp(Stepped(_value), MIN_SENSITIVITY, MAX_SENSITIVITY);

    public static float Brightness(float _value) => Mathf.Clamp(Stepped(_value), MIN_BRIGHTNESS, MAX_BRIGHTNESS);

    public static float FieldOfView(float _value) => Mathf.Clamp(Mathf.Round(_value), MIN_FOV, MAX_FOV);

    private static float Stepped(float _value) => Mathf.Round(_value / STEP) * STEP;
}
