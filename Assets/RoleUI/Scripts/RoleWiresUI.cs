using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>
    /// Minijogo "Ligue os 3 fios". Escolha o fio com A/D (ou setas) e aperte 1/2/3 para ligar na tomada.
    /// Cada cor tem também um símbolo (círculo, triângulo, quadrado) para quem não distingue vermelho e verde.
    /// </summary>
    public class RoleWiresUI : MonoBehaviour
    {
        public static bool Ativo { get; private set; }

        static RoleWiresUI _instancia;
        public static RoleWiresUI Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    var canvas = RoleUIKit.CriarCanvas("RoleWiresUI", 110);
                    _instancia = canvas.gameObject.AddComponent<RoleWiresUI>();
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

        static readonly Color[] Cores = { RoleTheme.Red, RoleTheme.Green, RoleTheme.Yellow };
        static readonly Vector2 TL = new Vector2(0f, 1f);
        static readonly Vector2 C = new Vector2(.5f, .5f);

        System.Action _aoConcluir, _aoCancelar;
        Transform _raiz;
        GameObject _conteudo;
        RectTransform _painel, _area, _seta;
        TextMeshProUGUI _msg;
        readonly int[] _corDaTomada = new int[3];
        readonly bool[] _ligado = new bool[3];
        readonly RectTransform[] _fioTinta = new RectTransform[3];
        readonly RectTransform[] _fioCor = new RectTransform[3];
        readonly GameObject[] _moldura = new GameObject[3];
        int _sel;
        bool _encerrando, _resolvido;

        public void Abrir(System.Action aoConcluir, System.Action aoCancelar = null)
        {
            _aoConcluir = aoConcluir;
            _aoCancelar = aoCancelar;
            _resolvido = false;
            gameObject.SetActive(true);
            Ativo = true;
            _encerrando = false;
            Montar();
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
            for (int i = 0; i < 3; i++) _ligado[i] = false;

            var veu = RoleUIKit.Caixa(_conteudo.transform, "veu", new Color(0f, 0f, 0f, .6f));
            RoleUIKit.Esticar(veu.rectTransform);
            veu.raycastTarget = true;

            _painel = RoleUIKit.Painel(_conteudo.transform, "Painel", RoleTheme.Panel, 5f);
            RoleUIKit.Ancorar(_painel, C, C, new Vector2(0f, -10f), new Vector2(920f, 530f));

            var et = RoleUIKit.Etiqueta(_painel, "titulo", RoleStrings.FiosTitulo, RoleTheme.Paper, 34f);
            et.raiz.anchorMin = et.raiz.anchorMax = TL;
            et.raiz.pivot = new Vector2(0f, .5f);
            et.raiz.anchoredPosition = new Vector2(34f, 0f);
            et.raiz.localRotation = Quaternion.Euler(0f, 0f, 2f);

            var fio = RoleUIKit.Texto(_painel, "h_fio", RoleStrings.FiosCabecalhoFio, 30f, RoleTheme.Paper, RoleTheme.Marker);
            RoleUIKit.Ancorar(fio.rectTransform, TL, TL, new Vector2(60f, -50f), new Vector2(200f, 44f));
            var tom = RoleUIKit.Texto(_painel, "h_tomada", RoleStrings.FiosCabecalhoTomada, 30f, RoleTheme.Paper, RoleTheme.Marker, TextAlignmentOptions.Right);
            RoleUIKit.Ancorar(tom.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -50f), new Vector2(240f, 44f));

            _area = RoleUIKit.Rect("area", _painel);
            RoleUIKit.Ancorar(_area, TL, TL, new Vector2(50f, -110f), new Vector2(820f, 300f));

            Embaralhar();

            for (int i = 0; i < 3; i++)
            {
                _fioTinta[i] = NovoFio("fio_tinta", RoleTheme.Ink);
                _fioCor[i] = NovoFio("fio", Cores[i]);
            }

            for (int i = 0; i < 3; i++)
            {
                float y = -(50f + 100f * i);

                var mold = RoleUIKit.Caixa(_area, "moldura", RoleTheme.Paper);
                RoleUIKit.Ancorar(mold.rectTransform, TL, C, new Vector2(84f, y), new Vector2(100f, 70f));
                _moldura[i] = mold.gameObject;

                var plug = RoleUIKit.Caixa(_area, "plug", RoleTheme.Ink);
                RoleUIKit.Ancorar(plug.rectTransform, TL, C, new Vector2(84f, y), new Vector2(88f, 60f));
                var pf = RoleUIKit.Caixa(plug.transform, "fundo", Cores[i]);
                RoleUIKit.Esticar(pf.rectTransform, 4f, 4f, 4f, 4f);
                Simbolo(plug.transform, i, RoleTheme.Ink);

                int c = _corDaTomada[i];
                var tomada = RoleUIKit.Caixa(_area, "tomada", RoleTheme.Ink);
                RoleUIKit.Ancorar(tomada.rectTransform, TL, C, new Vector2(720f, y), new Vector2(88f, 60f));
                var anel = RoleUIKit.Caixa(tomada.transform, "anel", Cores[c]);
                RoleUIKit.Esticar(anel.rectTransform, 4f, 4f, 4f, 4f);
                var miolo = RoleUIKit.Caixa(anel.transform, "miolo", RoleTheme.Dark);
                RoleUIKit.Esticar(miolo.rectTransform, 6f, 6f, 6f, 6f);
                Simbolo(tomada.transform, c, Cores[c]);

                var num = RoleUIKit.Caixa(_area, "num", RoleTheme.Paper);
                num.sprite = RoleUIKit.Forma(0);
                RoleUIKit.Ancorar(num.rectTransform, TL, C, new Vector2(796f, y), new Vector2(38f, 38f));
                var nt = RoleUIKit.Texto(num.transform, "n", (i + 1).ToString(), 22f, RoleTheme.Ink, RoleTheme.Body, TextAlignmentOptions.Center);
                nt.fontStyle = FontStyles.Bold;
                RoleUIKit.Esticar(nt.rectTransform);
            }

            var seta = RoleUIKit.Caixa(_area, "seta", RoleTheme.Paper);
            seta.sprite = RoleUIKit.Forma(1);
            RoleUIKit.Ancorar(seta.rectTransform, TL, C, Vector2.zero, new Vector2(24f, 24f));
            seta.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            _seta = seta.rectTransform;

            _msg = RoleUIKit.Texto(_painel, "msg", RoleStrings.FiosInstrucaoInicial, 18f, RoleTheme.Muted, RoleTheme.Body, TextAlignmentOptions.Center);
            RoleUIKit.Ancorar(_msg.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 78f), new Vector2(860f, 30f));
            var dicas = RoleUIKit.Dicas(_painel, "dicas", RoleTheme.Muted, false,
                RoleStrings.FiosDicaEscolherTecla + "|" + RoleStrings.FiosDicaEscolherAcao,
                RoleStrings.FiosDicaLigarTecla + "|" + RoleStrings.FiosDicaLigarAcao,
                RoleStrings.FiosDicaCancelarTecla + "|" + RoleStrings.FiosDicaCancelarAcao);
            RoleUIKit.Ancorar(dicas, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 26f), Vector2.zero);

            _sel = 0;
            Marcar();
        }

        RectTransform NovoFio(string nome, Color cor)
        {
            var img = RoleUIKit.Caixa(_area, nome, cor);
            var r = img.rectTransform;
            r.anchorMin = TL;
            r.anchorMax = TL;
            r.pivot = new Vector2(0f, .5f);
            img.gameObject.SetActive(false);
            return r;
        }

        static void Simbolo(Transform pai, int forma, Color cor)
        {
            var s = RoleUIKit.Caixa(pai, "simbolo", cor);
            s.sprite = RoleUIKit.Forma(forma);
            RoleUIKit.Ancorar(s.rectTransform, C, C, Vector2.zero, new Vector2(28f, 28f));
        }

        // Sorteia qual cor fica em cada tomada, garantindo que não seja a mesma ordem dos fios.
        void Embaralhar()
        {
            do
            {
                for (int i = 0; i < 3; i++) _corDaTomada[i] = i;
                for (int i = 2; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _corDaTomada[i];
                    _corDaTomada[i] = _corDaTomada[j];
                    _corDaTomada[j] = tmp;
                }
            } while (_corDaTomada[0] == 0 && _corDaTomada[1] == 1 && _corDaTomada[2] == 2);
        }

        bool TodosLigados() { return _ligado[0] && _ligado[1] && _ligado[2]; }

        void Marcar()
        {
            for (int i = 0; i < 3; i++) _moldura[i].SetActive(i == _sel && !_ligado[i]);
            _seta.gameObject.SetActive(!TodosLigados());
            _seta.anchoredPosition = new Vector2(22f, -(50f + 100f * _sel));
        }

        /// <summary>Move a seleção do fio (-1 ou +1).</summary>
        public void Mover(int dir)
        {
            if (!Ativo || _encerrando || _resolvido) return;
            if (dir == 0) dir = 1;
            dir = dir > 0 ? 1 : -1;
            int anterior = _sel;
            for (int k = 0; k < 3; k++)
            {
                _sel = (_sel + dir + 3) % 3;
                if (!_ligado[_sel]) break;
            }
            Marcar();
            if (anterior != _sel) RoleUIEvents.DispararNavegar();
        }

        /// <summary>Liga o fio selecionado à tomada informada (0 a 2).</summary>
        public void Ligar(int tomada)
        {
            if (!Ativo || _encerrando || _resolvido || _ligado[_sel]) return;
            if (tomada < 0 || tomada > 2) return;
            if (_corDaTomada[tomada] != _sel)
            {
                _msg.text = RoleStrings.FiosTomadaIncorreta;
                RoleUIEvents.DispararErrar();
                StartCoroutine(Tremer());
                return;
            }
            _ligado[_sel] = true;
            RoleUIEvents.DispararAcertar();
            var a = new Vector2(84f + 44f, -(50f + 100f * _sel));
            var b = new Vector2(720f - 44f, -(50f + 100f * tomada));
            Segmento(_fioTinta[_sel], a, b, 18f);
            Segmento(_fioCor[_sel], a, b, 9f);
            if (TodosLigados())
            {
                _msg.text = RoleStrings.FiosConcluido;
                Marcar();
                StartCoroutine(Concluir());
            }
            else
            {
                _msg.text = RoleStrings.FiosAcertoParcial;
                Mover(1);
            }
        }

        /// <summary>Confirma a ligação tentando a tomada correspondente ao fio selecionado.</summary>
        public void Confirmar()
        {
            if (!Ativo || _encerrando || _resolvido) return;
            for (int i = 0; i < 3; i++)
            {
                if (_corDaTomada[i] == _sel)
                {
                    Ligar(i);
                    return;
                }
            }
        }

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

        static void Segmento(RectTransform r, Vector2 a, Vector2 b, float espessura)
        {
            r.gameObject.SetActive(true);
            var d = b - a;
            r.anchoredPosition = a;
            r.sizeDelta = new Vector2(d.magnitude, espessura);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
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

        IEnumerator Concluir()
        {
            _encerrando = true;
            yield return new WaitForSecondsRealtime(.7f);
            if (_resolvido) yield break;
            _resolvido = true;
            Fechar();
            var cb = _aoConcluir;
            _aoConcluir = null;
            cb?.Invoke();
        }

        void Update()
        {
            if (!Ativo || !lerTeclado || _encerrando || _resolvido || _painel == null) return;
            if (RoleInput.Esquerda() || RoleInput.Cima()) Mover(-1);
            else if (RoleInput.Direita() || RoleInput.Baixo()) Mover(1);
            for (int n = 1; n <= 3; n++) if (RoleInput.Numero(n)) Ligar(n - 1);
            if (RoleInput.Cancelar()) Cancelar();
        }

        void OnDisable() { Ativo = false; }

        void OnDestroy() { Ativo = false; }
    }
}
