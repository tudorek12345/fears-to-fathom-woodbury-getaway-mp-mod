using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace WoodburySpectatorSync.Coop
{
    // The client receives the host UI's fade state. Its native intro coroutine
    // can still finish required startup, without repainting an older black frame.
    [DefaultExecutionOrder(10000)]
    internal sealed class NativeFadeMirror : MonoBehaviour
    {
        private static readonly FieldInfo Fade = typeof(UIManager).GetField("fadeCanvas", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        private static readonly FieldInfo Image = typeof(UIManager).GetField("fadeBlackImage", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        private static readonly FieldInfo Intro = typeof(PizzerriaUIManager).GetField("whiteIntroCanvas", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        private GameObject _fade, _intro;
        private Image _image;
        private bool? _fadeActive, _introActive;
        private float? _alpha;
        internal static int Alpha(PizzerriaUIManager ui) => Image?.GetValue(ui) is Image image ? Mathf.RoundToInt(image.color.a * 1000f) : 0;
        internal static void Apply(PizzerriaUIManager ui, string name, int value)
        {
            var mirror = ui.GetComponent<NativeFadeMirror>();
            if (mirror == null) {
                mirror = ui.gameObject.AddComponent<NativeFadeMirror>();
                mirror._fade = Fade?.GetValue(ui) as GameObject; mirror._intro = Intro?.GetValue(ui) as GameObject;
                mirror._image = Image?.GetValue(ui) as Image;
            }
            if (name == "FadeCanvas") mirror._fadeActive = value != 0;
            if (name == "WhiteIntroCanvas") mirror._introActive = value != 0;
            if (name == "FadeAlpha") mirror._alpha = Mathf.Clamp01(value / 1000f);
            mirror.LateUpdate();
        }
        private void LateUpdate()
        {
            if (_fade != null && _fadeActive.HasValue && _fade.activeSelf != _fadeActive.Value) _fade.SetActive(_fadeActive.Value);
            if (_intro != null && _introActive.HasValue && _intro.activeSelf != _introActive.Value) _intro.SetActive(_introActive.Value);
            if (_image != null && _alpha.HasValue) { var color = _image.color; color.a = _alpha.Value; _image.color = color; }
        }
    }
}
