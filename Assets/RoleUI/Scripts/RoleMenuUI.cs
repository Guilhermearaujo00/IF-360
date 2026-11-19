using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace RoleUI
{
    /// <summary>Menu principal graffiti. Navegação: setas ou W/S, Enter/Espaço seleciona, A/D ajusta, Esc cancela. Suporta mouse (hover/click) e itens desabilitados.</summary>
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
        bool[] _habilitado;
        RectTransform[] _itemRaiz;
        Image[] _fundo;
        GameObject[] _vermelho, _verde, _marcador;
        TextMeshProUGUI[] _rotulo;
        TextMeshProUGUI[] _valor;
        int _sel;
        bool _resolvido;
        bool _ativoInstancia;
        int _frameIgnorarCancelar = -1;

        /// <summary>Cria o menu (começa fechado). Se não passar logo, tenta Resources/RoleUI/logo e, sem ele, usa o título em texto.</summary>
        public static RoleMenuUI Criar(string[] itens, System.Action<int> aoEscolher, Sprite logo = null)
        {
            return Criar(itens, aoEscolher, logo, null);
        }

        /// <summary>Cria o menu com subtítulo de tela opcional (ex.: Menu Principal, Pausa, Configurações).</summary>
        public static RoleMenuUI Criar(string[] itens, System.Action<int> aoEscolher, Sprite logo, string subtitulo)
        {
            var canvas = RoleUIKit.CriarCanvas("RoleMenuUI", 100);
            if (canvas.GetComponent<GraphicRaycaster>() == null)
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            GarantirEventSystem();

            var menu = canvas.gameObject.AddComponent<RoleMenuUI>();
            menu._itens = itens;
            menu.aoEscolher = aoEscolher;
            if (logo == null) logo = Resources.Load<Sprite>("RoleUI/logo");
            menu.Construir(canvas.transform, logo, subtitulo);
            canvas.gameObject.SetActive(false);
            return menu;
        }

        static void GarantirEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void Construir(Transform raiz, Sprite logo, string subtitulo)
        {
            var topo = new Vector2(.5f, 1f);
            var fundo = RoleUIKit.Caixa(raiz, "fundo", new Color(0.07f, 0.07f, 0.07f, 1f));
            RoleUIKit.Esticar(fundo.rectTransform);
            fundo.raycastTarget = true;
            Brilho(raiz, RoleTheme.Green, new Vector2(-420f, 180f));
            Brilho(raiz, RoleTheme.Red, new Vector2(420f, -190f));
            var mt = RoleUIKit.MeioTomImg(raiz, "meio_tom", new Color(1f, 1f, 1f, .07f));
            RoleUIKit.Esticar(mt.rectTransform);

            float yLista;
            if (logo != null)
            {
                var img = RoleUIKit.Caixa(raiz, "logo", Color.white);
                img.sprite = logo;
                img.preserveAspect = true;
                // Logo no topo com altura reduzida para abrir espaço ao subtítulo e à lista
                RoleUIKit.Ancorar(img.rectTransform, topo, topo, new Vector2(0f, -18f), new Vector2(680f, 280f));

                if (!string.IsNullOrWhiteSpace(subtitulo))
                {
                    var st = RoleUIKit.Texto(raiz, "subtitulo", subtitulo, 32f, RoleTheme.Paper, RoleTheme.Marker, TextAlignmentOptions.Center);
                    RoleUIKit.Ancorar(st.rectTransform, topo, topo, new Vector2(0f, -288f), new Vector2(900f, 44f));
                    yLista = -344f;
                }
                else
                {
                    yLista = -314f;
                }
            }
            else
            {
                var t = RoleUIKit.TextoGraffiti(raiz, "titulo", RoleStrings.MenuTituloFallback, 96f);
                RoleUIKit.Ancorar(t, topo, topo, new Vector2(0f, -24f), new Vector2(900f, 220f));
                t.localRotation = Quaternion.Euler(0f, 0f, 3f);

                if (!string.IsNullOrWhiteSpace(subtitulo))
                {
                    var st = RoleUIKit.Texto(raiz, "subtitulo", subtitulo, 32f, RoleTheme.Paper, RoleTheme.Marker, TextAlignmentOptions.Center);
                    RoleUIKit.Ancorar(st.rectTransform, topo, topo, new Vector2(0f, -242f), new Vector2(900f, 44f));
                    yLista = -298f;
                }
                else
                {
                    yLista = -266f;
                }
            }

            var lista = RoleUIKit.Rect("lista", raiz);
            RoleUIKit.Ancorar(lista, topo, topo, new Vector2(0f, yLista), new Vector2(480f, 0f));
            var v = lista.gameObject.AddComponent<VerticalLayoutGroup>();
            RoleUIKit.ConfigurarV(v, 12f, TextAnchor.UpperCenter);
            v.childForceExpandWidth = true;
            var fit = lista.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            int n = _itens.Length;
            _habilitado = new bool[n];
            _itemRaiz = new RectTransform[n];
            _fundo = new Image[n];
            _vermelho = new GameObject[n];
            _verde = new GameObject[n];
            _marcador = new GameObject[n];
            _rotulo = new TextMeshProUGUI[n];
            _valor = new TextMeshProUGUI[n];
            for (int i = 0; i < n; i++)
            {
                _habilitado[i] = true;
                var item = RoleUIKit.Painel(lista, "item_" + i, RoleTheme.Dark, 4f);
                _itemRaiz[i] = item;
                item.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
                foreach (Transform c in item) c.gameObject.AddComponent<RoleSkew>();
                _fundo[i] = item.Find("fundo").GetComponent<Image>();
                _vermelho[i] = item.Find("vermelho").gameObject;
                _verde[i] = item.Find("verde").gameObject;

                var m = RoleUIKit.Caixa(item, "marcador", RoleTheme.Red);
                RoleUIKit.Ancorar(m.rectTransform, new Vector2(0f, .5f), new Vector2(.5f, .5f), new Vector2(28f, 0f), new Vector2(14f, 14f));
                m.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _marcador[i] = m.gameObject;

                var r = RoleUIKit.Texto(item, "rotulo", _itens[i], 24f, RoleTheme.Paper, RoleTheme.Body, TextAlignmentOptions.MidlineLeft);
                var rtRotulo = r.rectTransform;
                rtRotulo.anchorMin = Vector2.zero;
                rtRotulo.anchorMax = Vector2.one;
                rtRotulo.pivot = new Vector2(0.5f, 0.5f);
                rtRotulo.offsetMin = new Vector2(44f, 4f);
                rtRotulo.offsetMax = new Vector2(-18f, -4f);
                r.textWrappingMode = TextWrappingModes.NoWrap;
                r.overflowMode = TextOverflowModes.Ellipsis;
                r.raycastTarget = false;
                _rotulo[i] = r;

                var val = RoleUIKit.Texto(item, "valor", string.Empty, 20f, RoleTheme.Paper, RoleTheme.Body, TextAlignmentOptions.MidlineRight);
                var rtValor = val.rectTransform;
                rtValor.anchorMin = new Vector2(1f, 0f);
                rtValor.anchorMax = new Vector2(1f, 1f);
                rtValor.pivot = new Vector2(1f, 0.5f);
                rtValor.offsetMin = new Vector2(-210f, 4f);
                rtValor.offsetMax = new Vector2(-14f, -4f);
                val.textWrappingMode = TextWrappingModes.NoWrap;
                val.overflowMode = TextOverflowModes.Ellipsis;
                val.raycastTarget = false;
                _valor[i] = val;

                // Garante que textos fiquem acima dos layers do painel
                r.transform.SetAsLastSibling();
                val.transform.SetAsLastSibling();

                ConfigurarMouse(item.gameObject, i);
            }

            var dicas = RoleUIKit.Dicas(raiz, "dicas", RoleTheme.Muted, false,
                RoleStrings.MenuDicaNavegarTecla + "|" + RoleStrings.MenuDicaNavegarAcao,
                RoleStrings.MenuDicaSelecionarTecla + "|" + RoleStrings.MenuDicaSelecionarAcao,
                RoleStrings.MenuDicaAjustarTecla + "|" + RoleStrings.MenuDicaAjustarAcao,
                RoleStrings.MenuDicaFecharTecla + "|" + RoleStrings.MenuDicaFecharAcao);
            RoleUIKit.Ancorar(dicas, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 24f), Vector2.zero);
            var dicasFitter = dicas.GetComponent<ContentSizeFitter>();
            if (dicasFitter != null)
            {
                dicasFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                dicasFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }

        void ConfigurarMouse(GameObject alvo, int indice)
        {
            var trigger = alvo.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => AoPassarMouse(indice));
            trigger.triggers.Add(enter);

            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => AoClicarMouse(indice));
            trigger.triggers.Add(click);
        }

        void AoPassarMouse(int indice)
        {
            if (!_ativoInstancia || _resolvido) return;
            if (indice < 0 || indice >= _itens.Length) return;
            if (!_habilitado[indice]) return;
            Selecionar(indice);
        }

        void AoClicarMouse(int indice)
        {
            if (!_ativoInstancia || _resolvido) return;
            if (indice < 0 || indice >= _itens.Length) return;
            if (!_habilitado[indice]) return;
            Selecionar(indice);
            Confirmar();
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
            _frameIgnorarCancelar = Time.frameCount;
            gameObject.SetActive(true);
            _ativoInstancia = true;
            Ativo = true;
            _sel = PrimeiroHabilitado(0, 1);
            if (_sel < 0) _sel = 0;
            Atualizar();
            RoleUIEvents.DispararAbrir();
        }

        public void Fechar()
        {
            if (!_ativoInstancia && !gameObject.activeSelf) return;
            bool estavaAtivo = _ativoInstancia;
            _ativoInstancia = false;
            if (Ativo) Ativo = false;
            gameObject.SetActive(false);
            if (estavaAtivo) RoleUIEvents.DispararFechar();
        }

        /// <summary>Habilita ou desabilita um item do menu.</summary>
        public void DefinirHabilitado(int indice, bool habilitado)
        {
            if (indice < 0 || indice >= _itens.Length) return;
            _habilitado[indice] = habilitado;
            if (!habilitado && _sel == indice)
            {
                int prox = PrimeiroHabilitado(indice + 1, 1);
                if (prox < 0) prox = PrimeiroHabilitado(indice - 1, -1);
                if (prox >= 0) _sel = prox;
            }
            Atualizar();
        }

        /// <summary>Atualiza o rótulo de um item.</summary>
        public void DefinirRotulo(int indice, string texto)
        {
            if (_itens == null || indice < 0 || indice >= _itens.Length) return;
            _itens[indice] = texto ?? string.Empty;
            if (_rotulo != null && indice < _rotulo.Length && _rotulo[indice] != null)
                _rotulo[indice].text = _itens[indice];
        }

        /// <summary>Atualiza o valor exibido de um item.</summary>
        public void DefinirValor(int indice, string texto)
        {
            if (_valor == null || indice < 0 || indice >= _valor.Length) return;
            if (_valor[indice] == null) return;

            string valor = texto ?? string.Empty;
            _valor[indice].text = valor;

            if (_rotulo != null && indice < _rotulo.Length && _rotulo[indice] != null)
            {
                bool temValor = !string.IsNullOrEmpty(valor);
                var rt = _rotulo[indice].rectTransform;
                rt.offsetMax = new Vector2(temValor ? -214f : -18f, -4f);
            }
        }

        /// <summary>Permite marcar a instância como resolvida (evita reprocessar input/callbacks).</summary>
        public void DefinirResolvido(bool resolvido)
        {
            _resolvido = resolvido;
        }

        /// <summary>Índice do item atualmente selecionado.</summary>
        public int IndiceSelecionado => _sel;

        /// <summary>Indica se esta instância está ativa.</summary>
        public bool EstaAtivo => _ativoInstancia;

        /// <summary>Oculta temporariamente sem disparar evento de fechar (uso em submenus).</summary>
        public void SuspenderInteracao()
        {
            _ativoInstancia = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Reexibe após suspensão temporária.</summary>
        public void RetomarInteracao()
        {
            _resolvido = false;
            _frameIgnorarCancelar = Time.frameCount;
            gameObject.SetActive(true);
            _ativoInstancia = true;
            Ativo = true;
            Atualizar();
        }

        public void Selecionar(int i)
        {
            if (_itens == null || _itens.Length == 0) return;
            i = Mathf.Clamp(i, 0, _itens.Length - 1);
            if (!_habilitado[i])
            {
                int prox = PrimeiroHabilitado(i, 1);
                if (prox < 0) prox = PrimeiroHabilitado(i, -1);
                if (prox >= 0) i = prox;
            }
            int anterior = _sel;
            _sel = i;
            Atualizar();
            if (anterior != _sel) RoleUIEvents.DispararNavegar();
        }

        int PrimeiroHabilitado(int inicio, int direcao)
        {
            if (_itens == null || _itens.Length == 0) return -1;
            int n = _itens.Length;
            int i = ((inicio % n) + n) % n;
            for (int k = 0; k < n; k++)
            {
                if (_habilitado[i]) return i;
                i = ((i + direcao) % n + n) % n;
            }
            return -1;
        }

        void Atualizar()
        {
            if (_itens == null) return;
            for (int i = 0; i < _itens.Length; i++)
            {
                bool hab = _habilitado[i];
                bool sel = hab && i == _sel;
                _fundo[i].color = !hab ? new Color(0.12f, 0.12f, 0.12f, 1f) : (sel ? RoleTheme.Paper : RoleTheme.Dark);
                _rotulo[i].color = !hab ? new Color(RoleTheme.Muted.r, RoleTheme.Muted.g, RoleTheme.Muted.b, 0.45f) : (sel ? RoleTheme.Ink : RoleTheme.Paper);
                _rotulo[i].fontStyle = sel ? FontStyles.Bold : FontStyles.Normal;
                if (_valor != null && i < _valor.Length && _valor[i] != null)
                    _valor[i].color = !hab ? new Color(RoleTheme.Muted.r, RoleTheme.Muted.g, RoleTheme.Muted.b, 0.45f) : (sel ? RoleTheme.Ink : RoleTheme.Paper);
                _vermelho[i].SetActive(sel);
                _verde[i].SetActive(sel);
                _marcador[i].SetActive(sel);
            }
        }

        /// <summary>Move a seleção no menu (direção -1 para cima, +1 para baixo).</summary>
        public void Mover(int direcao)
        {
            if (!_ativoInstancia || _resolvido || direcao == 0) return;
            Selecionar(IndiceNavegacao(direcao > 0 ? 1 : -1));
        }

        /// <summary>Confirma o item selecionado.</summary>
        public void Confirmar()
        {
            if (_resolvido || aoEscolher == null) return;
            if (_sel < 0 || _sel >= _itens.Length) return;
            if (!_habilitado[_sel]) return;
            _resolvido = true;
            RoleUIEvents.DispararConfirmar();
            aoEscolher(_sel);
        }

        /// <summary>Cancela/fecha o menu.</summary>
        public void Cancelar()
        {
            if (_resolvido || aoCancelar == null) return;
            _resolvido = true;
            RoleUIEvents.DispararCancelar();
            aoCancelar();
        }

        void Update()
        {
            if (!_ativoInstancia || !lerTeclado || _resolvido) return;
            if (RoleInput.Cima()) Mover(-1);
            else if (RoleInput.Baixo()) Mover(1);
            else if (RoleInput.Confirmar()) Confirmar();
            else if (RoleInput.Esquerda() && aoAjustar != null) aoAjustar(_sel, -1);
            else if (RoleInput.Direita() && aoAjustar != null) aoAjustar(_sel, 1);
            else if (RoleInput.Cancelar() && Time.frameCount != _frameIgnorarCancelar) Cancelar();
        }

        int IndiceNavegacao(int direcao)
        {
            int prox = PrimeiroHabilitado(_sel + direcao, direcao);
            return prox >= 0 ? prox : _sel;
        }

        void OnDisable()
        {
            if (_ativoInstancia) _ativoInstancia = false;
            if (Ativo) Ativo = false;
        }

        void OnDestroy()
        {
            if (_ativoInstancia) _ativoInstancia = false;
            if (Ativo) Ativo = false;
        }
    }
}
