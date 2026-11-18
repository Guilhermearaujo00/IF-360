using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    [System.Serializable]
    public struct RoleAlvo
    {
        public string nome;
        public bool feito;
        public RoleAlvo(string nome, bool feito) { this.nome = nome; this.feito = feito; }
    }

    /// <summary>Cartão da Jornada (missões) no canto superior esquerdo.</summary>
    public class RoleJornadaHUD : MonoBehaviour
    {
        static RoleJornadaHUD _instancia;
        public static RoleJornadaHUD Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    var canvas = RoleUIKit.CriarCanvas("RoleJornadaHUD", 50);
                    _instancia = canvas.gameObject.AddComponent<RoleJornadaHUD>();
                    _instancia.Construir(canvas.transform);
                    DontDestroyOnLoad(canvas.gameObject);
                }
                return _instancia;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            _instancia = null;
        }

        GameObject _cartao;
        TextMeshProUGUI _topo, _objetivo, _progresso;
        Transform _chips, _segmentos;

        void Construir(Transform raiz)
        {
            var p = RoleUIKit.Painel(raiz, "Cartao", RoleTheme.Ink, 4f);
            _cartao = p.gameObject;
            RoleUIKit.Ancorar(p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -36f), new Vector2(420f, 0f));
            var v = p.gameObject.AddComponent<VerticalLayoutGroup>();
            RoleUIKit.ConfigurarV(v, 8f, TextAnchor.UpperLeft, new RectOffset(24, 24, 34, 22));
            v.childForceExpandWidth = true;
            var fit = p.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var et = RoleUIKit.Etiqueta(p, "etiqueta", RoleStrings.JornadaTitulo, RoleTheme.Green, 26f);
            et.raiz.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            et.raiz.anchorMin = et.raiz.anchorMax = new Vector2(0f, 1f);
            et.raiz.pivot = new Vector2(0f, .5f);
            et.raiz.anchoredPosition = new Vector2(20f, 0f);
            et.raiz.localRotation = Quaternion.Euler(0f, 0f, 3f);

            _topo = RoleUIKit.Texto(p, "topo", "", 15f, new Color32(255, 107, 97, 255), RoleTheme.Body);
            _topo.fontStyle = FontStyles.Bold;
            _objetivo = RoleUIKit.Texto(p, "objetivo", "", 20f, RoleTheme.Paper, RoleTheme.Body);

            var chips = RoleUIKit.Rect("chips", p);
            RoleUIKit.ConfigurarH(chips.gameObject.AddComponent<HorizontalLayoutGroup>(), 8f, TextAnchor.MiddleLeft);
            _chips = chips;

            var seg = RoleUIKit.Rect("segmentos", p);
            var h = seg.gameObject.AddComponent<HorizontalLayoutGroup>();
            RoleUIKit.ConfigurarH(h, 6f, TextAnchor.MiddleCenter);
            h.childForceExpandWidth = true;
            _segmentos = seg;

            _progresso = RoleUIKit.Texto(p, "progresso", "", 15f, RoleTheme.Muted, RoleTheme.Body);
            _cartao.SetActive(false);
        }

        public void Atualizar(string topo, string objetivo, IList<RoleAlvo> alvos, int concluidas, int total)
        {
            _topo.text = topo;
            _topo.gameObject.SetActive(!string.IsNullOrEmpty(topo));
            _objetivo.text = objetivo;

            RoleUIKit.LimparFilhos(_chips);
            bool temAlvos = alvos != null && alvos.Count > 0;
            if (temAlvos) foreach (var a in alvos) Chip(a);
            _chips.gameObject.SetActive(temAlvos);

            RoleUIKit.LimparFilhos(_segmentos);
            for (int i = 0; i < total; i++) Segmento(i < concluidas);
            _progresso.text = string.Format(RoleStrings.JornadaProgressoFormato, concluidas, total);

            bool estavaAtivo = _cartao != null && _cartao.activeSelf;
            _cartao.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_cartao.transform);
            if (!estavaAtivo) RoleUIEvents.DispararAbrir();
        }

        public void Esconder()
        {
            if (_cartao == null || !_cartao.activeSelf) return;
            _cartao.SetActive(false);
            RoleUIEvents.DispararFechar();
        }

        void OnDisable() { }

        void OnDestroy() { if (_instancia == this) _instancia = null; }

        void Chip(RoleAlvo a)
        {
            var borda = RoleUIKit.Caixa(_chips, "chip", RoleTheme.Paper);
            RoleUIKit.ConfigurarH(borda.gameObject.AddComponent<HorizontalLayoutGroup>(), 0f, TextAnchor.MiddleCenter, new RectOffset(3, 3, 3, 3));
            var fundo = RoleUIKit.Caixa(borda.transform, "fundo", RoleTheme.Dark);
            RoleUIKit.ConfigurarH(fundo.gameObject.AddComponent<HorizontalLayoutGroup>(), 8f, TextAnchor.MiddleLeft, new RectOffset(8, 14, 5, 5));
            var marca = RoleUIKit.Caixa(fundo.transform, "marca", a.feito ? RoleTheme.Green : new Color(1f, 1f, 1f, .35f));
            marca.sprite = RoleUIKit.Forma(0);
            var le = marca.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 18f;
            le.preferredHeight = 18f;
            var t = RoleUIKit.Texto(fundo.transform, "nome", a.nome, 18f, RoleTheme.Paper, RoleTheme.Body);
            t.fontStyle = a.feito ? (FontStyles.Bold | FontStyles.Strikethrough) : FontStyles.Bold;
        }

        void Segmento(bool feito)
        {
            var b = RoleUIKit.Caixa(_segmentos, "seg", RoleTheme.Paper);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 16f;
            le.flexibleWidth = 1f;
            var i = RoleUIKit.Caixa(b.transform, "in", feito ? RoleTheme.Green : RoleTheme.Ink);
            RoleUIKit.Esticar(i.rectTransform, 3f, 3f, 3f, 3f);
        }
    }
}
