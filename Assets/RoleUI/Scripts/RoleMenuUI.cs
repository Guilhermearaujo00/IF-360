using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>Menu principal graffiti. Navegação: setas ou W/S, Enter/Espaço seleciona, A/D ajusta, Esc cancela.</summary>
    public class RoleMenuUI : MonoBehaviour
    {
        public static bool Ativo { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            Ativo = false;
        }

        public bool lerTeclado = true;
        public System.Action<int> aoEscolher;
        public System.Action aoCancelar;
        public System.Action<int, int> aoAjustar; // (indice, direcao -1/+1)

        string[] _itens;
        Image[] _fundo;
        GameObject[] _vermelho, _verde, _marcador;
        TextMeshProUGUI[] _rotulo;
        int _sel;
        bool _resolvido;

        /// <summary>Cria o menu (começa fechado). Se não passar logo, tenta Resources/RoleUI/logo e, sem ele, usa o título em texto.</summary>
        public static RoleMenuUI Criar(string[] itens, System.Action<int> aoEscolher, Sprite logo = null)
        {
            var canvas = RoleUIKit.CriarCanvas("RoleMenuUI", 100);
            var menu = canvas.gameObject.AddComponent<RoleMenuUI>();
            menu._itens = itens;
            menu.aoEscolher = aoEscolher;
            if (logo == null) logo = Resources.Load<Sprite>("RoleUI/logo");
            menu.Construir(canvas.transform, logo);
            canvas.gameObject.SetActive(false);
            return menu;
        }

        void Construir(Transform raiz, Sprite logo)
        {
            var topo = new Vector2(.5f, 1f);
            var fundo = RoleUIKit.Caixa(raiz, "fundo", new Color(0.07f, 0.07f, 0.07f, 1f));
            RoleUIKit.Esticar(fundo.rectTransform);
            fundo.raycastTarget = true;
            Brilho(raiz, RoleTheme.Green, new Vector2(-420f, 180f));
            Brilho(raiz, RoleTheme.Red, new Vector2(420f, -190f));
            var mt = RoleUIKit.MeioTomImg(raiz, "meio_tom", new Color(1f, 1f, 1f, .07f));
            RoleUIKit.Esticar(mt.rectTransform);

            if (logo != null)
            {
                var img = RoleUIKit.Caixa(raiz, "logo", Color.white);
                img.sprite = logo;
                img.preserveAspect = true;
                RoleUIKit.Ancorar(img.rectTransform, topo, topo, new Vector2(0f, -30f), new Vector2(720f, 400f));
            }
            else
            {
                var t = RoleUIKit.TextoGraffiti(raiz, "titulo", "ROLÊ\n<size=50%>NO CAMPUS</size>", 110f);
                RoleUIKit.Ancorar(t, topo, topo, new Vector2(0f, -34f), new Vector2(900f, 250f));
                t.localRotation = Quaternion.Euler(0f, 0f, 3f);
            }

            var lista = RoleUIKit.Rect("lista", raiz);
            RoleUIKit.Ancorar(lista, topo, topo, new Vector2(0f, -320f), new Vector2(420f, 0f));
            var v = lista.gameObject.AddComponent<VerticalLayoutGroup>();
            RoleUIKit.ConfigurarV(v, 14f, TextAnchor.UpperCenter);
            v.childForceExpandWidth = true;
            var fit = lista.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            int n = _itens.Length;
            _fundo = new Image[n];
            _vermelho = new GameObject[n];
            _verde = new GameObject[n];
            _marcador = new GameObject[n];
            _rotulo = new TextMeshProUGUI[n];
            for (int i = 0; i < n; i++)
            {
                var item = RoleUIKit.Painel(lista, "item_" + i, RoleTheme.Dark, 4f);
                item.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
                foreach (Transform c in item) c.gameObject.AddComponent<RoleSkew>();
                _fundo[i] = item.Find("fundo").GetComponent<Image>();
                _vermelho[i] = item.Find("vermelho").gameObject;
                _verde[i] = item.Find("verde").gameObject;

                var m = RoleUIKit.Caixa(item, "marcador", RoleTheme.Red);
                RoleUIKit.Ancorar(m.rectTransform, new Vector2(0f, .5f), new Vector2(.5f, .5f), new Vector2(28f, 0f), new Vector2(14f, 14f));
                m.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _marcador[i] = m.gameObject;

                var r = RoleUIKit.Texto(item, "rotulo", _itens[i], 28f, RoleTheme.Paper, RoleTheme.Body, TextAlignmentOptions.MidlineLeft);
                RoleUIKit.Esticar(r.rectTransform, 56f, 0f, 12f, 0f);
                _rotulo[i] = r;
            }

            var dicas = RoleUIKit.Dicas(raiz, "dicas", RoleTheme.Muted, false, "W S|navega", "Enter|seleciona", "A D|ajusta", "Esc|fecha");
            RoleUIKit.Ancorar(dicas, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 26f), Vector2.zero);
        }

        static void Brilho(Transform raiz, Color cor, Vector2 pos)
        {
            var b = RoleUIKit.Caixa(raiz, "brilho", new Color(cor.r, cor.g, cor.b, .22f));
            b.sprite = RoleUIKit.Forma(0);
            RoleUIKit.Ancorar(b.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(900f, 900f));
        }

        public void Abrir()
        {
            _resolvido = false;
            gameObject.SetActive(true);
            Ativo = true;
            _sel = 0;
            Atualizar();
        }

        public void Fechar()
        {
            if (!Ativo && !gameObject.activeSelf) return;
            Ativo = false;
            gameObject.SetActive(false);
        }

        public void Selecionar(int i)
        {
            _sel = Mathf.Clamp(i, 0, _itens.Length - 1);
            Atualizar();
        }

        void Atualizar()
        {
            for (int i = 0; i < _itens.Length; i++)
            {
                bool sel = i == _sel;
                _fundo[i].color = sel ? RoleTheme.Paper : RoleTheme.Dark;
                _rotulo[i].color = sel ? RoleTheme.Ink : RoleTheme.Paper;
                _rotulo[i].fontStyle = sel ? FontStyles.Bold : FontStyles.Normal;
                _vermelho[i].SetActive(sel);
                _verde[i].SetActive(sel);
                _marcador[i].SetActive(sel);
            }
        }

        void Update()
        {
            if (!Ativo || !lerTeclado || _resolvido) return;
            if (RoleInput.Cima()) Selecionar((_sel + _itens.Length - 1) % _itens.Length);
            else if (RoleInput.Baixo()) Selecionar((_sel + 1) % _itens.Length);
            else if (RoleInput.Confirmar() && aoEscolher != null)
            {
                _resolvido = true;
                aoEscolher(_sel);
            }
            else if (RoleInput.Esquerda() && aoAjustar != null) aoAjustar(_sel, -1);
            else if (RoleInput.Direita() && aoAjustar != null) aoAjustar(_sel, 1);
            else if (RoleInput.Cancelar() && aoCancelar != null)
            {
                _resolvido = true;
                aoCancelar();
            }
        }

        void OnDisable() { Ativo = false; }

        void OnDestroy() { Ativo = false; }
    }
}
