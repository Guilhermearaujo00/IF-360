using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>
    /// Minijogo "Compilação do Jogo": complete o padrão com a cor que falta, em etapas e contra o relógio.
    /// Teclas 1 a 5 escolhem a cor. Cada cor tem também um símbolo, para quem não distingue as cores.
    /// </summary>
    public class RoleCompileUI : MonoBehaviour
    {
        public static bool Ativo { get; private set; }

        static RoleCompileUI _instancia;
        public static RoleCompileUI Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    var canvas = RoleUIKit.CriarCanvas("RoleCompileUI", 120);
                    _instancia = canvas.gameObject.AddComponent<RoleCompileUI>();
                    _instancia._raiz = canvas.transform;
                    canvas.gameObject.SetActive(false);
                    DontDestroyOnLoad(canvas.gameObject);
                }
                return _instancia;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            _instancia = null;
            Ativo = false;
        }

        public bool lerTeclado = true;
        public int etapas = 3;
        public float tempoPorEtapa = 30f;
        public float penalidade = 3f;

        static readonly Color[] Cores = { RoleTheme.Red, RoleTheme.Green, RoleTheme.Yellow, RoleTheme.Paper, RoleTheme.Blue };
        static readonly Vector2 TC = new Vector2(.5f, 1f);
        static readonly Vector2 C = new Vector2(.5f, .5f);

        System.Action _aoConcluir, _aoFalhar, _aoCancelar;
        public System.Action<int> aoEscolherOpcao;
        Transform _raiz;
        GameObject _conteudo;
        RectTransform _painel, _linhaPadrao, _linhaOpcoes, _barra;
        Image _barraMiolo, _celulaOculta;
        TextMeshProUGUI _etapaTxt, _tempoTxt, _msg;
        readonly int[] _opcoes = new int[5];
        int[] _padrao;
        int _etapa, _faltando, _resposta, _ultimoSegundoExibido = -1;
        float _tempo;
        bool _encerrando, _resolvido;
        bool _modoExterno;
        int _quantidadeOpcoesExterna = 5;

        public void Abrir(System.Action aoConcluir, System.Action aoFalhar = null, System.Action aoCancelar = null)
        {
            _modoExterno = false;
            aoEscolherOpcao = null;
            _aoConcluir = aoConcluir;
            _aoFalhar = aoFalhar;
            _aoCancelar = aoCancelar;
            _resolvido = false;
            gameObject.SetActive(true);
            Ativo = true;
            _encerrando = false;
            _etapa = 0;
            Montar();
            ProximaEtapa();
            RoleUIEvents.DispararAbrir();
        }

        /// <summary>Abre a interface para controle externo (lógica/regras no chamador).</summary>
        public void AbrirExterno(System.Action aoCancelar = null, System.Action<int> aoEscolher = null)
        {
            _modoExterno = true;
            _aoConcluir = null;
            _aoFalhar = null;
            _aoCancelar = aoCancelar;
            aoEscolherOpcao = aoEscolher;
            _resolvido = false;
            _encerrando = false;
            _ultimoSegundoExibido = -1;
            _quantidadeOpcoesExterna = 5;
            gameObject.SetActive(true);
            Ativo = true;
            Montar();
            DefinirMensagem(string.Empty);
            DefinirTempo(0f, 1f);
            RoleUIEvents.DispararAbrir();
        }

        public void Fechar()
        {
            if (!Ativo && !gameObject.activeSelf) return;
            Ativo = false;
            gameObject.SetActive(false);
            RoleUIEvents.DispararFechar();
        }

        void Montar()
        {
            if (_conteudo != null) Destroy(_conteudo);
            _conteudo = RoleUIKit.Rect("conteudo", _raiz).gameObject;
            RoleUIKit.Esticar((RectTransform)_conteudo.transform);

            var veu = RoleUIKit.Caixa(_conteudo.transform, "veu", new Color(0f, 0f, 0f, .6f));
            RoleUIKit.Esticar(veu.rectTransform);
            veu.raycastTarget = true;

            _painel = RoleUIKit.Painel(_conteudo.transform, "Painel", RoleTheme.Panel, 5f);
            RoleUIKit.Ancorar(_painel, C, C, new Vector2(0f, -10f), new Vector2(920f, 590f));

            var et = RoleUIKit.Etiqueta(_painel, "titulo", RoleStrings.CompilacaoTitulo, RoleTheme.Paper, 34f);
            et.raiz.anchorMin = et.raiz.anchorMax = TC;
            et.raiz.pivot = new Vector2(0f, .5f);
            et.raiz.anchoredPosition = new Vector2(-426f, 0f);
            et.raiz.localRotation = Quaternion.Euler(0f, 0f, 2f);

            _etapaTxt = RoleUIKit.Texto(_painel, "etapa", "", 22f, RoleTheme.Paper, RoleTheme.Body, TextAlignmentOptions.Center);
            RoleUIKit.Ancorar(_etapaTxt.rectTransform, TC, TC, new Vector2(0f, -52f), new Vector2(400f, 30f));
            _tempoTxt = RoleUIKit.Texto(_painel, "tempo", "", 24f, RoleTheme.Yellow, RoleTheme.Body, TextAlignmentOptions.Center);
            _tempoTxt.fontStyle = FontStyles.Bold;
            RoleUIKit.Ancorar(_tempoTxt.rectTransform, TC, TC, new Vector2(0f, -86f), new Vector2(400f, 32f));

            var trilho = RoleUIKit.Caixa(_painel, "trilho", RoleTheme.Ink);
            RoleUIKit.Ancorar(trilho.rectTransform, TC, TC, new Vector2(0f, -134f), new Vector2(640f, 26f));
            var miolo = RoleUIKit.Caixa(trilho.transform, "miolo", RoleTheme.Dark);
            RoleUIKit.Esticar(miolo.rectTransform, 4f, 4f, 4f, 4f);
            _barraMiolo = RoleUIKit.Caixa(miolo.transform, "preenchimento", RoleTheme.Green);
            _barra = _barraMiolo.rectTransform;
            RoleUIKit.Esticar(_barra);

            _linhaPadrao = RoleUIKit.Rect("padrao", _painel);
            RoleUIKit.Ancorar(_linhaPadrao, TC, TC, new Vector2(0f, -186f), new Vector2(860f, 96f));
            RoleUIKit.ConfigurarH(_linhaPadrao.gameObject.AddComponent<HorizontalLayoutGroup>(), 12f, TextAnchor.MiddleCenter);

            _linhaOpcoes = RoleUIKit.Rect("opcoes", _painel);
            RoleUIKit.Ancorar(_linhaOpcoes, TC, TC, new Vector2(0f, -324f), new Vector2(860f, 150f));
            RoleUIKit.ConfigurarH(_linhaOpcoes.gameObject.AddComponent<HorizontalLayoutGroup>(), 22f, TextAnchor.UpperCenter);

            _msg = RoleUIKit.Texto(_painel, "msg", "", 20f, RoleTheme.Muted, RoleTheme.Body, TextAlignmentOptions.Center);
            RoleUIKit.Ancorar(_msg.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 80f), new Vector2(860f, 32f));
            var dicas = RoleUIKit.Dicas(_painel, "dicas", RoleTheme.Muted, false,
                RoleStrings.CompilacaoDicaEscolherTecla + "|" + RoleStrings.CompilacaoDicaEscolherAcao,
                RoleStrings.CompilacaoDicaCancelarTecla + "|" + RoleStrings.CompilacaoDicaCancelarAcao);
            RoleUIKit.Ancorar(dicas, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 26f), Vector2.zero);
        }

        void ProximaEtapa()
        {
            _etapa++;
            _tempo = tempoPorEtapa;
            _ultimoSegundoExibido = -1;
            _etapaTxt.text = string.Format(RoleStrings.CompilacaoEtapaFormato, _etapa, etapas);
            _msg.text = RoleStrings.CompilacaoInstrucao;

            int periodo = Mathf.Min(2 + _etapa, 5);
            var ordem = Embaralhada();
            _padrao = new int[periodo * 2];
            for (int i = 0; i < _padrao.Length; i++) _padrao[i] = ordem[i % periodo];
            _faltando = Random.Range(0, _padrao.Length);
            _resposta = _padrao[_faltando];

            RoleUIKit.LimparFilhos(_linhaPadrao);
            for (int i = 0; i < _padrao.Length; i++) Celula(i);

            var opc = Embaralhada();
            RoleUIKit.LimparFilhos(_linhaOpcoes);
            for (int k = 0; k < 5; k++)
            {
                _opcoes[k] = opc[k];
                Opcao(k, opc[k]);
            }
            AtualizarTempo();
        }

        static List<int> Embaralhada()
        {
            var l = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = l[i];
                l[i] = l[j];
                l[j] = tmp;
            }
            return l;
        }

        void Celula(int i)
        {
            bool oculta = i == _faltando;
            int cor = _padrao[i];
            var tinta = RoleUIKit.Caixa(_linhaPadrao, "celula", RoleTheme.Ink);
            int n = _padrao.Length;
            float lado = Mathf.Min(88f, (860f - 12f * (n - 1)) / n);
            var le = tinta.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = lado;
            le.preferredHeight = lado;
            var fundo = RoleUIKit.Caixa(tinta.transform, "fundo", oculta ? RoleTheme.Dark : Cores[cor]);
            RoleUIKit.Esticar(fundo.rectTransform, 4f, 4f, 4f, 4f);
            if (oculta)
            {
                _celulaOculta = fundo;
                var q = RoleUIKit.Texto(fundo.transform, "interrogacao", RoleStrings.CompilacaoInterrogacao, 60f, RoleTheme.Paper, RoleTheme.Marker, TextAlignmentOptions.Center);
                RoleUIKit.Esticar(q.rectTransform);
            }
            else RoleUIKit.Simbolo(fundo.transform, cor, RoleTheme.Ink, 36f);
        }

        void Opcao(int k, int cor)
        {
            var raiz = RoleUIKit.Rect("opcao", _linhaOpcoes);
            RoleUIKit.ConfigurarV(raiz.gameObject.AddComponent<VerticalLayoutGroup>(), 8f, TextAnchor.UpperCenter);
            var btn = RoleUIKit.Caixa(raiz, "botao", RoleTheme.Ink);
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 100f;
            le.preferredHeight = 100f;
            var f = RoleUIKit.Caixa(btn.transform, "fundo", Cores[cor]);
            RoleUIKit.Esticar(f.rectTransform, 4f, 4f, 4f, 4f);
            RoleUIKit.Simbolo(f.transform, cor, RoleTheme.Ink, 42f);

            var num = RoleUIKit.Caixa(raiz, "num", RoleTheme.Paper);
            num.sprite = RoleUIKit.Forma(0);
            var ln = num.gameObject.AddComponent<LayoutElement>();
            ln.preferredWidth = 36f;
            ln.preferredHeight = 36f;
            var nt = RoleUIKit.Texto(num.transform, "n", (k + 1).ToString(), 22f, RoleTheme.Ink, RoleTheme.Body, TextAlignmentOptions.Center);
            nt.fontStyle = FontStyles.Bold;
            RoleUIKit.Esticar(nt.rectTransform);
        }

        /// <summary>Escolhe a opção da posição k (0 a 4). Útil se você ler o teclado por conta própria.</summary>
        public void Escolher(int k)
        {
            if (!Ativo || _resolvido || k < 0) return;
            if (_modoExterno)
            {
                if (k >= _quantidadeOpcoesExterna) return;
                aoEscolherOpcao?.Invoke(k);
                return;
            }
            if (_encerrando || k > 4) return;
            if (_opcoes[k] == _resposta)
            {
                RoleUIKit.LimparFilhos(_celulaOculta.transform);
                _celulaOculta.color = Cores[_resposta];
                RoleUIKit.Simbolo(_celulaOculta.transform, _resposta, RoleTheme.Ink, 36f);
                _msg.text = RoleStrings.CompilacaoCerto;
                RoleUIEvents.DispararAcertar();
                StartCoroutine(Acertou());
            }
            else
            {
                _tempo = Mathf.Max(0f, _tempo - penalidade);
                _msg.text = string.Format(RoleStrings.CompilacaoErradoFormato, Mathf.RoundToInt(penalidade));
                RoleUIEvents.DispararErrar();
                StartCoroutine(Tremer());
            }
        }

        /// <summary>Move a seleção (sem efeito neste minijogo, que usa escolha direta por número).</summary>
        public void Mover(int direcao) { }

        /// <summary>Confirma a ação atual (sem efeito; use Escolher para selecionar uma cor).</summary>
        public void Confirmar() { }

        /// <summary>Liga/conecta (sem efeito neste minijogo).</summary>
        public void Ligar(int indice) { }

        /// <summary>Cancela o minijogo.</summary>
        public void Cancelar()
        {
            if (!Ativo || _resolvido) return;
            _resolvido = true;
            RoleUIEvents.DispararCancelar();
            Fechar();
            var cb = _aoCancelar;
            _aoCancelar = null;
            cb?.Invoke();
        }

        IEnumerator Acertou()
        {
            _encerrando = true;
            yield return new WaitForSecondsRealtime(.6f);
            if (_etapa >= etapas)
            {
                if (_resolvido) yield break;
                _resolvido = true;
                Fechar();
                var cb = _aoConcluir;
                _aoConcluir = null;
                cb?.Invoke();
            }
            else
            {
                _encerrando = false;
                ProximaEtapa();
            }
        }

        IEnumerator Falhou()
        {
            if (_resolvido) yield break;
            _encerrando = true;
            _msg.text = RoleStrings.CompilacaoTempoEsgotado;
            RoleUIEvents.DispararErrar();
            yield return new WaitForSecondsRealtime(.9f);
            if (_resolvido) yield break;
            _resolvido = true;
            Fechar();
            var cb = _aoFalhar;
            _aoFalhar = null;
            cb?.Invoke();
        }

        IEnumerator Tremer()
        {
            var basePos = new Vector2(0f, -10f);
            float t = 0f;
            while (t < .25f)
            {
                t += Time.unscaledDeltaTime;
                _painel.anchoredPosition = basePos + Random.insideUnitCircle * 8f;
                yield return null;
            }
            _painel.anchoredPosition = basePos;
        }

        void AtualizarTempo()
        {
            float p = Mathf.Clamp01(tempoPorEtapa <= 0f ? 0f : _tempo / tempoPorEtapa);
            DefinirTempo(_tempo, tempoPorEtapa);
        }

        /// <summary>Atualiza exibição de tempo/barra (modo externo).</summary>
        public void DefinirTempo(float restante, float total)
        {
            if (_painel == null) return;
            float tTotal = Mathf.Max(0.0001f, total);
            float tRestante = Mathf.Clamp(restante, 0f, tTotal);
            float p = Mathf.Clamp01(tRestante / tTotal);
            int seg = Mathf.CeilToInt(tRestante);
            if (seg != _ultimoSegundoExibido || _modoExterno)
            {
                _ultimoSegundoExibido = seg;
                if (_tempoTxt != null) _tempoTxt.SetText(RoleStrings.CompilacaoTempoFormato, seg);
            }
            if (_barra != null) _barra.anchorMax = new Vector2(p, 1f);
            bool folga = p > .33f;
            if (_barraMiolo != null) _barraMiolo.color = folga ? RoleTheme.Green : RoleTheme.Red;
            if (_tempoTxt != null) _tempoTxt.color = folga ? RoleTheme.Yellow : RoleTheme.Red;
        }

        /// <summary>Define a mensagem de status.</summary>
        public void DefinirMensagem(string mensagem, Color? cor = null)
        {
            if (_msg == null) return;
            _msg.text = mensagem ?? string.Empty;
            _msg.color = cor ?? RoleTheme.Muted;
        }

        /// <summary>Define o texto da etapa.</summary>
        public void DefinirEtapa(int atual, int total)
        {
            if (_etapaTxt == null) return;
            _etapaTxt.text = string.Format(RoleStrings.CompilacaoEtapaFormato, atual, total);
        }

        /// <summary>Renderiza uma rodada controlada externamente (cores arbitrárias).</summary>
        public void MostrarRodada(int etapaAtual, int totalEtapas, Color[] coresPadrao, int indiceOculto, Color[] coresOpcoes, float tempoRestante, float tempoTotal, string mensagem, Color? corMensagem = null)
        {
            if (_painel == null) Montar();
            _modoExterno = true;
            DefinirEtapa(etapaAtual, totalEtapas);
            DefinirMensagem(mensagem, corMensagem);

            if (_linhaPadrao != null) RoleUIKit.LimparFilhos(_linhaPadrao);
            int n = coresPadrao != null ? coresPadrao.Length : 0;
            _celulaOculta = null;
            for (int i = 0; i < n; i++)
            {
                bool oculta = i == indiceOculto;
                var tinta = RoleUIKit.Caixa(_linhaPadrao, "celula", RoleTheme.Ink);
                float lado = Mathf.Min(88f, n <= 0 ? 88f : (860f - 12f * (n - 1)) / n);
                var le = tinta.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = lado;
                le.preferredHeight = lado;
                Color corFundo = oculta ? RoleTheme.Dark : coresPadrao[i];
                var fundo = RoleUIKit.Caixa(tinta.transform, "fundo", corFundo);
                RoleUIKit.Esticar(fundo.rectTransform, 4f, 4f, 4f, 4f);
                if (oculta)
                {
                    _celulaOculta = fundo;
                    var q = RoleUIKit.Texto(fundo.transform, "interrogacao", RoleStrings.CompilacaoInterrogacao, 60f, RoleTheme.Paper, RoleTheme.Marker, TextAlignmentOptions.Center);
                    RoleUIKit.Esticar(q.rectTransform);
                }
            }

            if (_linhaOpcoes != null) RoleUIKit.LimparFilhos(_linhaOpcoes);
            _quantidadeOpcoesExterna = coresOpcoes != null ? coresOpcoes.Length : 0;
            for (int k = 0; k < _quantidadeOpcoesExterna; k++)
            {
                var raiz = RoleUIKit.Rect("opcao", _linhaOpcoes);
                RoleUIKit.ConfigurarV(raiz.gameObject.AddComponent<VerticalLayoutGroup>(), 8f, TextAnchor.UpperCenter);
                var btn = RoleUIKit.Caixa(raiz, "botao", RoleTheme.Ink);
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 100f;
                le.preferredHeight = 100f;
                var f = RoleUIKit.Caixa(btn.transform, "fundo", coresOpcoes[k]);
                RoleUIKit.Esticar(f.rectTransform, 4f, 4f, 4f, 4f);

                var num = RoleUIKit.Caixa(raiz, "num", RoleTheme.Paper);
                num.sprite = RoleUIKit.Forma(0);
                var ln = num.gameObject.AddComponent<LayoutElement>();
                ln.preferredWidth = 36f;
                ln.preferredHeight = 36f;
                var nt = RoleUIKit.Texto(num.transform, "n", (k + 1).ToString(), 22f, RoleTheme.Ink, RoleTheme.Body, TextAlignmentOptions.Center);
                nt.fontStyle = FontStyles.Bold;
                RoleUIKit.Esticar(nt.rectTransform);
            }

            _tempo = tempoRestante;
            tempoPorEtapa = Mathf.Max(0.0001f, tempoTotal);
            _ultimoSegundoExibido = -1;
            DefinirTempo(tempoRestante, tempoTotal);
        }

        void Update()
        {
            if (!Ativo || _resolvido || _painel == null) return;

            if (_modoExterno)
            {
                if (!lerTeclado) return;
                for (int n = 1; n <= _quantidadeOpcoesExterna; n++) if (RoleInput.Numero(n)) Escolher(n - 1);
                if (RoleInput.Cancelar()) Cancelar();
                return;
            }

            if (_encerrando) return;
            _tempo -= Time.unscaledDeltaTime;
            if (_tempo <= 0f)
            {
                _tempo = 0f;
                AtualizarTempo();
                StartCoroutine(Falhou());
                return;
            }
            AtualizarTempo();
            if (!lerTeclado) return;
            for (int n = 1; n <= 5; n++) if (RoleInput.Numero(n)) Escolher(n - 1);
            if (RoleInput.Cancelar()) Cancelar();
        }

        void OnDisable() { Ativo = false; }

        void OnDestroy() { Ativo = false; }
    }
}
