using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>Peças reutilizáveis: painel com contorno e sombra vermelha/verde, etiqueta, tecla, meio-tom.</summary>
    public static class RoleUIKit
    {
        public static readonly Vector2 SombraVermelha = new Vector2(9f, -9f);
        public static readonly Vector2 SombraVerde = new Vector2(-5f, 5f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos() { }

        public static Canvas CriarCanvas(string nome, int ordem)
        {
            var go = new GameObject(nome, typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = ordem;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280f, 720f);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static RectTransform Rect(string nome, Transform pai)
        {
            var go = new GameObject(nome, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(pai, false);
            return r;
        }

        public static void Esticar(RectTransform r, float esq = 0f, float topo = 0f, float dir = 0f, float baixo = 0f)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(esq, baixo);
            r.offsetMax = new Vector2(-dir, -topo);
        }

        public static void Ancorar(RectTransform r, Vector2 ancora, Vector2 pivo, Vector2 pos, Vector2 tam)
        {
            r.anchorMin = ancora;
            r.anchorMax = ancora;
            r.pivot = pivo;
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
        }

        public static Image Caixa(Transform pai, string nome, Color cor)
        {
            var r = Rect(nome, pai);
            var img = r.gameObject.AddComponent<Image>();
            img.color = cor;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Texto(Transform pai, string nome, string conteudo, float tamanho, Color cor,
            TMP_FontAsset fonte = null, TextAlignmentOptions alinhamento = TextAlignmentOptions.Left)
        {
            var r = Rect(nome, pai);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = fonte != null ? fonte : RoleTheme.Body;
            t.text = conteudo;
            t.fontSize = tamanho;
            t.color = cor;
            t.alignment = alinhamento;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Painel em camadas: sombra verde, sombra vermelha, contorno preto e fundo.</summary>
        public static RectTransform Painel(Transform pai, string nome, Color fundo, float borda = 5f)
        {
            var raiz = Rect(nome, pai);
            Camada(raiz, "verde", RoleTheme.Green, SombraVerde, 0f);
            Camada(raiz, "vermelho", RoleTheme.Red, SombraVermelha, 0f);
            Camada(raiz, "tinta", RoleTheme.Ink, Vector2.zero, 0f);
            Camada(raiz, "fundo", fundo, Vector2.zero, borda);
            return raiz;
        }

        static void Camada(RectTransform pai, string nome, Color cor, Vector2 desloc, float inset)
        {
            var img = Caixa(pai, nome, cor);
            var r = img.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = desloc + new Vector2(inset, inset);
            r.offsetMax = desloc + new Vector2(-inset, -inset);
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        static Sprite _meioTom;
        static readonly Sprite[] _formas = new Sprite[5];

        public static Sprite MeioTom()
        {
            if (_meioTom != null) return _meioTom;
            const int n = 12;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(3.2f - d)));
                }
            tex.Apply();
            _meioTom = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            return _meioTom;
        }

        public static Image MeioTomImg(Transform pai, string nome, Color cor)
        {
            var img = Caixa(pai, nome, cor);
            img.sprite = MeioTom();
            img.type = Image.Type.Tiled;
            return img;
        }

        /// <summary>0 = círculo, 1 = triângulo (aponta para cima), 2 = quadrado, 3 = losango, 4 = cruz.</summary>
        public static Sprite Forma(int tipo)
        {
            if (_formas[tipo] != null) return _formas[tipo];
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2f - 1f;
                    float v = (y + .5f) / n * 2f - 1f;
                    float a;
                    if (tipo == 0) a = Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * n * .5f);
                    else if (tipo == 1)
                    {
                        float t = (0.9f - v) / 1.8f;
                        a = Mathf.Clamp01((t * 0.95f - Mathf.Abs(u)) * n * .5f)
                            * Mathf.Clamp01((v + 0.9f) * n * .5f) * Mathf.Clamp01((0.9f - v) * n * .5f);
                    }
                    else if (tipo == 2) a = Mathf.Clamp01((0.8f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * n * .5f);
                    else if (tipo == 3) a = Mathf.Clamp01((0.9f - (Mathf.Abs(u) + Mathf.Abs(v))) * n * .35f);
                    else a = Mathf.Clamp01((0.24f - Mathf.Min(Mathf.Abs(u), Mathf.Abs(v))) * n * .5f)
                             * Mathf.Clamp01((0.85f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * n * .5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            _formas[tipo] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
            return _formas[tipo];
        }

        public static void Simbolo(Transform pai, int forma, Color cor, float tamanho)
        {
            var s = Caixa(pai, "simbolo", cor);
            s.sprite = Forma(forma);
            Ancorar(s.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(tamanho, tamanho));
        }

        public static void ConfigurarH(HorizontalLayoutGroup h, float espaco, TextAnchor alin, RectOffset pad = null)
        {
            h.spacing = espaco;
            h.childAlignment = alin;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            if (pad != null) h.padding = pad;
        }

        public static void ConfigurarV(VerticalLayoutGroup v, float espaco, TextAnchor alin, RectOffset pad = null)
        {
            v.spacing = espaco;
            v.childAlignment = alin;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            if (pad != null) v.padding = pad;
        }

        public static void LimparFilhos(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i);
                c.SetParent(null);
                Object.Destroy(c.gameObject);
            }
        }

        public static RectTransform Tecla(Transform pai, string rotulo, bool escura)
        {
            var img = Caixa(pai, "tecla", escura ? RoleTheme.Ink : RoleTheme.Paper);
            ConfigurarH(img.gameObject.AddComponent<HorizontalLayoutGroup>(), 0f, TextAnchor.MiddleCenter, new RectOffset(9, 9, 3, 3));
            var t = Texto(img.transform, "t", rotulo, 16f, escura ? RoleTheme.Paper : RoleTheme.Ink, RoleTheme.Body, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold;
            img.gameObject.AddComponent<LayoutElement>().minWidth = 28f;
            return img.rectTransform;
        }

        /// <summary>Linha de dicas. Cada par é "tecla|rótulo".</summary>
        public static RectTransform Dicas(Transform pai, string nome, Color corTexto, bool teclasEscuras, params string[] pares)
        {
            var raiz = Rect(nome, pai);
            ConfigurarH(raiz.gameObject.AddComponent<HorizontalLayoutGroup>(), 8f, TextAnchor.MiddleCenter);
            var f = raiz.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach (var par in pares)
            {
                var p = par.Split('|');
                Tecla(raiz, p[0], teclasEscuras);
                Texto(raiz, "rotulo", p[1], 17f, corTexto);
            }
            return raiz;
        }

        /// <summary>Texto branco com contorno preto e duplos deslocados em verde e vermelho (como o logo).</summary>
        public static RectTransform TextoGraffiti(Transform pai, string nome, string conteudo, float tamanho)
        {
            var raiz = Rect(nome, pai);
            Esticar(raiz);
            CamadaTexto(raiz, conteudo, tamanho, RoleTheme.Green, new Vector2(-5f, 4f));
            CamadaTexto(raiz, conteudo, tamanho, RoleTheme.Red, new Vector2(6f, -5f));
            CamadaTexto(raiz, conteudo, tamanho, RoleTheme.Paper, Vector2.zero);
            return raiz;
        }

        static void CamadaTexto(RectTransform raiz, string conteudo, float tamanho, Color cor, Vector2 desloc)
        {
            var t = Texto(raiz, "camada", conteudo, tamanho, cor, RoleTheme.Marker, TextAlignmentOptions.Center);
            Esticar(t.rectTransform);
            t.rectTransform.offsetMin = desloc;
            t.rectTransform.offsetMax = desloc;
            t.outlineWidth = 0.28f;
            t.outlineColor = (Color32)RoleTheme.Ink;
        }

        /// <summary>Etiqueta de marcador com contorno preto, que se ajusta ao texto.</summary>
        public static (RectTransform raiz, TextMeshProUGUI texto, Image fundo) Etiqueta(Transform pai, string nome, string conteudo, Color cor, float tamanho)
        {
            var tinta = Caixa(pai, nome, RoleTheme.Ink);
            ConfigurarH(tinta.gameObject.AddComponent<HorizontalLayoutGroup>(), 0f, TextAnchor.MiddleCenter, new RectOffset(4, 4, 4, 4));
            var fundo = Caixa(tinta.transform, "fundo", cor);
            ConfigurarH(fundo.gameObject.AddComponent<HorizontalLayoutGroup>(), 0f, TextAnchor.MiddleCenter, new RectOffset(26, 26, 2, 2));
            var t = Texto(fundo.transform, "texto", conteudo, tamanho, RoleTheme.Ink, RoleTheme.Marker, TextAlignmentOptions.Center);
            var f = tinta.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return (tinta.rectTransform, t, fundo);
        }
    }
}
