using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RoleUI
{
    /// <summary>Paleta e fontes do "Rolê no Campus".</summary>
    public static class RoleTheme
    {
        public static readonly Color Ink    = new Color32(11, 11, 11, 255);
        public static readonly Color Paper  = new Color32(247, 245, 238, 255);
        public static readonly Color Red    = new Color32(232, 38, 28, 255);
        public static readonly Color Green  = new Color32(0, 179, 60, 255);
        public static readonly Color Yellow = new Color32(255, 210, 31, 255);
        public static readonly Color Blue   = new Color32(60, 141, 255, 255);
        public static readonly Color Dark   = new Color32(28, 28, 28, 255);
        public static readonly Color Panel  = new Color32(21, 21, 21, 255);
        public static readonly Color Muted  = new Color32(214, 214, 214, 255);

        static TMP_FontAsset _marker, _body;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            _marker = null;
            _body = null;
        }

        /// <summary>Títulos e etiquetas (Permanent Marker).</summary>
        public static TMP_FontAsset Marker
        {
            get { if (_marker == null) _marker = Carregar("PermanentMarker-Regular"); return _marker; }
        }

        /// <summary>Texto corrido (Rubik Medium).</summary>
        public static TMP_FontAsset Body
        {
            get { if (_body == null) _body = Carregar("Rubik-Medium"); return _body; }
        }

        // Procura em Resources/RoleUI: primeiro um "<nome> SDF" já gerado, depois o .ttf (vira fonte dinâmica).
        static TMP_FontAsset Carregar(string nome)
        {
            var pronto = Resources.Load<TMP_FontAsset>("RoleUI/" + nome + " SDF");
            if (pronto != null) return pronto;
            var fonte = Resources.Load<Font>("RoleUI/" + nome);
            if (fonte != null) return TMP_FontAsset.CreateFontAsset(fonte);
            return TMP_Settings.defaultFontAsset;
        }
    }

    /// <summary>Teclas lógicas, funciona com Input System novo ou antigo.</summary>
    public static class RoleInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool P(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        public static bool Cima() { return P(Key.UpArrow) || P(Key.W); }
        public static bool Baixo() { return P(Key.DownArrow) || P(Key.S); }
        public static bool Esquerda() { return P(Key.LeftArrow) || P(Key.A); }
        public static bool Direita() { return P(Key.RightArrow) || P(Key.D); }
        public static bool Confirmar() { return P(Key.Enter) || P(Key.Space); }
        public static bool Interagir() { return P(Key.E); }
        public static bool Cancelar() { return P(Key.Escape); }
        static readonly Key[] Digitos = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
        public static bool Numero(int n) { return P(Digitos[Mathf.Clamp(n, 1, 5) - 1]); }
#else
        static bool P(KeyCode k) { return Input.GetKeyDown(k); }
        public static bool Cima() { return P(KeyCode.UpArrow) || P(KeyCode.W); }
        public static bool Baixo() { return P(KeyCode.DownArrow) || P(KeyCode.S); }
        public static bool Esquerda() { return P(KeyCode.LeftArrow) || P(KeyCode.A); }
        public static bool Direita() { return P(KeyCode.RightArrow) || P(KeyCode.D); }
        public static bool Confirmar() { return P(KeyCode.Return) || P(KeyCode.Space); }
        public static bool Interagir() { return P(KeyCode.E); }
        public static bool Cancelar() { return P(KeyCode.Escape); }
        public static bool Numero(int n) { return P((KeyCode)((int)KeyCode.Alpha1 + Mathf.Clamp(n, 1, 5) - 1)); }
#endif
    }
}
