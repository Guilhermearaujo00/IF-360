using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>
    /// Tela de carregamento opaca, por cima de tudo. Use Mostrar/Definir/Esconder à mão,
    /// ou Carregar("NomeDaCena") para trocar de cena com a barra andando sozinha.
    /// </summary>
    public class RoleLoadingUI : MonoBehaviour
    {
        public static bool Ativo { get; private set; }

        static RoleLoadingUI _instancia;
        public static RoleLoadingUI Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    var canvas = RoleUIKit.CriarCanvas("RoleLoadingUI", 300);
                    _instancia = canvas.gameObject.AddComponent<RoleLoadingUI>();
                    _instancia.Construir(canvas.transform);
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

        public string[] dicas;

        static string[] _pctCache;

        RectTransform _titulo, _preenchimento;
        TextMeshProUGUI _pct, _dica;
        readonly RectTransform[] _quadrados = new RectTransform[3];
        float _alvo, _atual;
        int _ultimoPct = -1;

        void Construir(Transform raiz)
        {
            if (dicas == null || dicas.Length == 0)
                dicas = (string[])RoleStrings.CarregandoDicasPadrao.Clone();

            var fundo = RoleUIKit.Caixa(raiz, "fundo", new Color(0.07f, 0.07f, 0.07f, 1f));
            RoleUIKit.Esticar(fundo.rectTransform);
            fundo.raycastTarget = true;
            Brilho(raiz, RoleTheme.Green, new Vector2(-420f, 180f));
            Brilho(raiz, RoleTheme.Red, new Vector2(420f, -190f));
            var mt = RoleUIKit.MeioTomImg(raiz, "meio_tom", new Color(1f, 1f, 1f, .07f));
            RoleUIKit.Esticar(mt.rectTransform);

            _titulo = RoleUIKit.TextoGraffiti(raiz, "titulo", "CARREGANDO", 100f);
            RoleUIKit.Ancorar(_titulo, C, C, new Vector2(0f, 140f), new Vector2(1000f, 170f));
            _titulo.localRotation = Quaternion.Euler(0f, 0f, 2f);

            var cores = new[] { RoleTheme.Red, RoleTheme.Green, RoleTheme.Yellow };
            for (int i = 0; i < 3; i++)
            {
                var q = RoleUIKit.Caixa(raiz, "quadrado", cores[i]);
                RoleUIKit.Ancorar(q.rectTransform, C, C, new Vector2(-40f + 40f * i, 44f), new Vector2(22f, 22f));
                _quadrados[i] = q.rectTransform;
            }

            var barra = RoleUIKit.Painel(raiz, "barra", RoleTheme.Dark, 5f);
            RoleUIKit.Ancorar(barra, C, C, new Vector2(0f, -30f), new Vector2(760f, 56f));
            var fill = RoleUIKit.Caixa(barra, "preenchimento", RoleTheme.Green);
            _preenchimento = fill.rectTransform;
            _preenchimento.anchorMin = Vector2.zero;
            _preenchimento.anchorMax = new Vector2(0f, 1f);
            _preenchimento.offsetMin = new Vector2(9f, 9f);
            _preenchimento.offsetMax = new Vector2(-9f, -9f);
            var pt = RoleUIKit.MeioTomImg(fill.transform, "meio_tom", new Color(0f, 0f, 0f, .25f));
            RoleUIKit.Esticar(pt.rectTransform);

            _pct = RoleUIKit.Texto(raiz, "pct", "Progresso: 0%", 28f, RoleTheme.Paper, RoleTheme.Body, TextAlignmentOptions.Center);
            RoleUIKit.Ancorar(_pct.rectTransform, C, new Vector2(.5f, 1f), new Vector2(0f, -76f), new Vector2(600f, 40f));
            _dica = RoleUIKit.Texto(raiz, "dica", "", 20f, RoleTheme.Muted, RoleTheme.Body, TextAlignmentOptions.Center);
            RoleUIKit.Ancorar(_dica.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 50f), new Vector2(1000f, 34f));
        }

        static readonly Vector2 C = new Vector2(.5f, .5f);

        static void Brilho(Transform raiz, Color cor, Vector2 pos)
        {
            var b = RoleUIKit.Caixa(raiz, "brilho", new Color(cor.r, cor.g, cor.b, .22f));
            b.sprite = RoleUIKit.Forma(0);
            RoleUIKit.Ancorar(b.rectTransform, C, C, pos, new Vector2(900f, 900f));
        }

        public void Mostrar(string titulo = RoleStrings.CarregandoTituloPadrao)
        {
            foreach (var t in _titulo.GetComponentsInChildren<TextMeshProUGUI>()) t.text = titulo;
            _alvo = 0f;
            _atual = 0f;
            _ultimoPct = -1;
            _dica.text = dicas != null && dicas.Length > 0 ? dicas[Random.Range(0, dicas.Length)] : "";
            gameObject.SetActive(true);
            Ativo = true;
            Aplicar();
            RoleUIEvents.DispararAbrir();
        }

        public void Definir(float progresso01) { _alvo = Mathf.Clamp01(progresso01); }

        public void Esconder()
        {
            if (!Ativo && !gameObject.activeSelf) return;
            Ativo = false;
            gameObject.SetActive(false);
            RoleUIEvents.DispararFechar();
        }

        /// <summary>Troca de cena mostrando a barra. Chame a partir de qualquer lugar.</summary>
        public void Carregar(string cena, System.Action aoTerminar = null)
        {
            Mostrar();
            StartCoroutine(CarregarRotina(cena, aoTerminar));
        }

        IEnumerator CarregarRotina(string cena, System.Action fim)
        {
            var op = SceneManager.LoadSceneAsync(cena);
            op.allowSceneActivation = false;
            float t = 0f;
            while (op.progress < .9f || t < .6f)
            {
                t += Time.unscaledDeltaTime;
                Definir(Mathf.Min(op.progress / .9f, t / .6f));
                yield return null;
            }
            Definir(1f);
            while (_atual < .999f) yield return null;
            yield return new WaitForSecondsRealtime(.2f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
            Esconder();
            if (fim != null) fim();
        }

        void Update()
        {
            if (!Ativo) return;
            _atual = Mathf.MoveTowards(_atual, _alvo, Time.unscaledDeltaTime * 1.5f);
            Aplicar();
            float t = Time.unscaledTime * 6f;
            for (int i = 0; i < 3; i++)
            {
                var p = _quadrados[i].anchoredPosition;
                _quadrados[i].anchoredPosition = new Vector2(p.x, 44f + Mathf.Sin(t + i * 0.9f) * 10f);
            }
        }

        void Aplicar()
        {
            _preenchimento.anchorMax = new Vector2(_atual, 1f);
            _preenchimento.gameObject.SetActive(_atual > .02f);
            int pct = Mathf.RoundToInt(_atual * 100f);
            if (pct == _ultimoPct) return;
            _ultimoPct = pct;
            if (_pctCache == null)
            {
                _pctCache = new string[101];
                for (int i = 0; i <= 100; i++) _pctCache[i] = string.Format(RoleStrings.CarregandoProgressoFormato, i);
            }
            _pct.text = _pctCache[pct];
        }

        void OnDisable() { Ativo = false; }

        void OnDestroy() { Ativo = false; }
    }
}
