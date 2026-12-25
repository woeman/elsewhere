namespace UnityEngine.InputSystem.Controls {
 public class ButtonControl { public bool isPressed; public bool wasPressedThisFrame; public bool wasReleasedThisFrame; public float ReadValue()=>0; }
 public class KeyControl : ButtonControl {}
 public class AxisControl { public float ReadValue()=>0; }
 public class Vector2Control { public UnityEngine.Vector2 ReadValue()=>default; }
 public class StickControl : Vector2Control { public ButtonControl up,down,left,right; }
 public class DpadControl : Vector2Control { public ButtonControl up,down,left,right; }
}
namespace UnityEngine.InputSystem { using UnityEngine.InputSystem.Controls;
 public class InputDevice { public string displayName; public string name; }
 public class Keyboard : InputDevice { public static Keyboard current; public KeyControl anyKey;
  public KeyControl aKey;
  public KeyControl bKey;
  public KeyControl cKey;
  public KeyControl dKey;
  public KeyControl eKey;
  public KeyControl fKey;
  public KeyControl gKey;
  public KeyControl hKey;
  public KeyControl iKey;
  public KeyControl jKey;
  public KeyControl kKey;
  public KeyControl lKey;
  public KeyControl mKey;
  public KeyControl nKey;
  public KeyControl oKey;
  public KeyControl pKey;
  public KeyControl qKey;
  public KeyControl rKey;
  public KeyControl sKey;
  public KeyControl tKey;
  public KeyControl uKey;
  public KeyControl vKey;
  public KeyControl wKey;
  public KeyControl xKey;
  public KeyControl yKey;
  public KeyControl zKey;
  public KeyControl digit0Key;
  public KeyControl digit1Key;
  public KeyControl digit2Key;
  public KeyControl digit3Key;
  public KeyControl digit4Key;
  public KeyControl digit5Key;
  public KeyControl digit6Key;
  public KeyControl digit7Key;
  public KeyControl digit8Key;
  public KeyControl digit9Key;
  public KeyControl numpad0Key;
  public KeyControl numpad1Key;
  public KeyControl numpad2Key;
  public KeyControl numpad3Key;
  public KeyControl numpad4Key;
  public KeyControl numpad5Key;
  public KeyControl numpad6Key;
  public KeyControl numpad7Key;
  public KeyControl numpad8Key;
  public KeyControl numpad9Key;
  public KeyControl f1Key;
  public KeyControl f2Key;
  public KeyControl f3Key;
  public KeyControl f4Key;
  public KeyControl f5Key;
  public KeyControl f6Key;
  public KeyControl f7Key;
  public KeyControl f8Key;
  public KeyControl f9Key;
  public KeyControl f10Key;
  public KeyControl f11Key;
  public KeyControl f12Key;
  public KeyControl spaceKey;
  public KeyControl enterKey;
  public KeyControl numpadEnterKey;
  public KeyControl escapeKey;
  public KeyControl tabKey;
  public KeyControl backspaceKey;
  public KeyControl leftShiftKey;
  public KeyControl rightShiftKey;
  public KeyControl leftCtrlKey;
  public KeyControl rightCtrlKey;
  public KeyControl leftAltKey;
  public KeyControl rightAltKey;
  public KeyControl upArrowKey;
  public KeyControl downArrowKey;
  public KeyControl leftArrowKey;
  public KeyControl rightArrowKey;
  public KeyControl minusKey;
  public KeyControl equalsKey;
  public KeyControl commaKey;
  public KeyControl periodKey;
  public KeyControl slashKey;
  public KeyControl semicolonKey;
  public KeyControl quoteKey;
  public KeyControl backquoteKey;
  public KeyControl leftBracketKey;
  public KeyControl rightBracketKey;
  public KeyControl backslashKey;
  public KeyControl deleteKey;
  public KeyControl homeKey;
  public KeyControl endKey;
  public KeyControl pageUpKey;
  public KeyControl pageDownKey;
 public KeyControl this[Key k] => null; }
 public enum Key { None, Space, Enter, Escape, A,B,C,D,E,F,G,H,I,J,K,L,M,N,O,P,Q,R,S,T,U,V,W,X,Y,Z, Digit0,Digit1,Digit2,Digit3,Digit4,Digit5,Digit6,Digit7,Digit8,Digit9, F1,F2,F3,F4,F5,F6,F7,F8,F9,F10,F11,F12, LeftShift, Tab }
 public class Gamepad : InputDevice { public static Gamepad current; public static System.Collections.Generic.IReadOnlyList<Gamepad> all;
  public ButtonControl buttonSouth,buttonNorth,buttonEast,buttonWest,leftShoulder,rightShoulder,leftTrigger,rightTrigger,startButton,selectButton,leftStickButton,rightStickButton,aButton,bButton,xButton,yButton;
  public StickControl leftStick,rightStick; public DpadControl dpad; public void SetMotorSpeeds(float a,float b){} public void ResetHaptics(){} }
 public class Mouse : InputDevice { public static Mouse current; public Vector2Control delta, scroll, position; public ButtonControl leftButton,rightButton,middleButton; }
}
namespace UnityEngine.Rendering.Universal { using UnityEngine.Rendering;
 public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
 public enum CameraRenderType { Base, Overlay }
 public class UniversalAdditionalCameraData : UnityEngine.MonoBehaviour { public bool renderPostProcessing; public AntialiasingMode antialiasing; public bool renderShadows; public UnityEngine.LayerMask volumeLayerMask; public bool allowHDROutput; public CameraRenderType renderType; }
 public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this UnityEngine.Camera c)=>null; }
 public class Bloom : VolumeComponent { public ClampedFloatParameter threshold,intensity,scatter; public ColorParameter tint; }
 public class MotionBlur : VolumeComponent { public ClampedFloatParameter intensity; }
 public class FilmGrain : VolumeComponent { public ClampedFloatParameter intensity; }
 public class Vignette : VolumeComponent { public ClampedFloatParameter intensity, smoothness; public ColorParameter color; }
 public class ColorAdjustments : VolumeComponent { public FloatParameter postExposure, contrast, saturation, hueShift; public ColorParameter colorFilter; }
 public enum TonemappingMode { None, Neutral, ACES }
 public class TonemappingModeParameter : VolumeParameter<TonemappingMode> {}
 public class Tonemapping : VolumeComponent { public TonemappingModeParameter mode; }
 public class LiftGammaGain : VolumeComponent { public Vector4Parameter lift, gamma, gain; }
 public class SplitToning : VolumeComponent { public ColorParameter shadows, highlights; public ClampedFloatParameter balance; }
 public class ChromaticAberration : VolumeComponent { public ClampedFloatParameter intensity; }
 public class LensDistortion : VolumeComponent { public ClampedFloatParameter intensity; }
 public class PaniniProjection : VolumeComponent { public ClampedFloatParameter distance; }
 public class DepthOfField : VolumeComponent { }
 public class WhiteBalance : VolumeComponent { public ClampedFloatParameter temperature, tint; }
}
namespace UnityEngine.Rendering {
 public class VolumeParameter<T> { public T value; public bool overrideState; public void Override(T v){} }
 public class FloatParameter : VolumeParameter<float> {}
 public class ClampedFloatParameter : FloatParameter {}
 public class ColorParameter : VolumeParameter<UnityEngine.Color> {}
 public class Vector4Parameter : VolumeParameter<UnityEngine.Vector4> {}
 public class VolumeComponent : UnityEngine.ScriptableObject { public bool active; }
 public class VolumeProfile : UnityEngine.ScriptableObject { public T Add<T>(bool o=false) where T:VolumeComponent=>null; public bool TryGet<T>(out T c) where T:VolumeComponent { c=null; return false; } }
 public class Volume : UnityEngine.MonoBehaviour { public bool isGlobal; public float priority; public float weight; public VolumeProfile sharedProfile; public VolumeProfile profile; }
}
