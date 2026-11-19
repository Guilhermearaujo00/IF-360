namespace IF360
{
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using RoleUI;

/// <summary>
/// Tela de carregamento para transições de cena.
/// </summary>
public class TelaCarregamento : MonoBehaviour
{
    public static TelaCarregamento Instancia { get; private set; }

    [Header("RoleUI")]
    [Tooltip("Quando ativo, usa a apresentação visual do kit RoleUI (integração em fases).")]
    [SerializeField] private bool usarRoleUI;

    /// <summary>Alternância global para uso do RoleUI quando a instância é criada em runtime.</summary>
    public static bool UsarRoleUIGlobal = true;

    private GameObject painel;
    private TMP_Text textoStatus;
    private TMP_Text textoProgresso;
    private Canvas canvas;
    private Coroutine rotinaCarregamento;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarInstancia()
    {
        Instancia = null;
        UsarRoleUIGlobal = true;
    }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
        CriarCanvasPersistente();
        ConstruirUI();
    }

    private void CriarCanvasPersistente()
    {
        if (canvas != null) return;
        var go = new GameObject("LoadingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
    }

    private void Start()
    {
        if (canvas == null) CriarCanvasPersistente();
        if (painel == null) ConstruirUI();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        // O canvas de loading é persistente (DontDestroyOnLoad), então o painel sobrevive.
        // Apenas garante que a UI exista.
        if (canvas == null) CriarCanvasPersistente();
        if (painel == null) ConstruirUI();
    }

    private void ConstruirUI()
    {
        if (painel != null) return;
        if (canvas == null) return;

        painel = new GameObject("TelaCarregamento", typeof(RectTransform), typeof(Image));
        painel.transform.SetParent(canvas.transform, false);
        var rt = painel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1920f, 1080f);
        painel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.95f);

        // Texto "Carregando..."
        var goTexto = new GameObject("TextoCarregando", typeof(RectTransform));
        goTexto.transform.SetParent(painel.transform, false);
        var rtTexto = goTexto.GetComponent<RectTransform>();
        rtTexto.anchorMin = rtTexto.anchorMax = new Vector2(0.5f, 0.5f);
        rtTexto.pivot = new Vector2(0.5f, 0.5f);
        rtTexto.anchoredPosition = new Vector2(0f, 40f);
        rtTexto.sizeDelta = new Vector2(800f, 100f);
        var txt = goTexto.AddComponent<TextMeshProUGUI>();
        txt.text = "CARREGANDO";
        txt.fontSize = 48f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        textoStatus = txt;

        // Progresso / Dicas
        var goProg = new GameObject("Progresso", typeof(RectTransform));
        goProg.transform.SetParent(painel.transform, false);
        var rtProg = goProg.GetComponent<RectTransform>();
        rtProg.anchorMin = rtProg.anchorMax = new Vector2(0.5f, 0.5f);
        rtProg.pivot = new Vector2(0.5f, 0.5f);
        rtProg.anchoredPosition = new Vector2(0f, -60f);
        rtProg.sizeDelta = new Vector2(800f, 60f);
        textoProgresso = goProg.AddComponent<TextMeshProUGUI>();
        textoProgresso.text = "";
        textoProgresso.fontSize = 28f;
        textoProgresso.alignment = TextAlignmentOptions.Center;
        textoProgresso.color = new Color(0.8f, 0.8f, 0.8f);

        painel.SetActive(false);
    }

    /// <summary>
    /// Carrega uma cena de forma assíncrona mostrando a tela de carregamento.
    /// </summary>
    public void CarregarCena(string nomeCena, float tempoMinimo = 1f)
    {
        if (rotinaCarregamento != null) StopCoroutine(rotinaCarregamento);
        rotinaCarregamento = StartCoroutine(CarregarCenaRoutine(nomeCena, tempoMinimo));
    }

    private IEnumerator CarregarCenaRoutine(string nomeCena, float tempoMinimo)
    {
        bool usarRole = usarRoleUI || UsarRoleUIGlobal;

        if (usarRole)
        {
            RoleLoadingUI.Instancia.Mostrar(RoleStrings.CarregandoTituloPadrao);
            float tempoInicio = Time.realtimeSinceStartup;

            AsyncOperation async = SceneManager.LoadSceneAsync(nomeCena);
            if (async == null)
            {
                Debug.LogWarning($"[TelaCarregamento] Cena '{nomeCena}' não encontrada no Build Settings.");
                RoleLoadingUI.Instancia.Esconder();
                yield break;
            }
            async.allowSceneActivation = false;

            while (!async.isDone)
            {
                float progresso = Mathf.Clamp01(async.progress / 0.9f);
                RoleLoadingUI.Instancia.Definir(progresso);

                if (async.progress >= 0.9f)
                {
                    float tempoDecorrido = Time.realtimeSinceStartup - tempoInicio;
                    if (tempoDecorrido >= tempoMinimo)
                    {
                        async.allowSceneActivation = true;
                    }
                }

                yield return null;
            }

            RoleLoadingUI.Instancia.Definir(1f);
            // Aguarda a barra visualizar o progresso final e estabiliza a cena.
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;
            yield return null;
            RoleLoadingUI.Instancia.Esconder();
            yield break;
        }

        // Garante UI construída
        if (painel == null)
        {
            if (canvas == null) CriarCanvasPersistente();
            ConstruirUI();
        }

        // Sem painel, carrega direto.
        if (painel == null)
        {
            Debug.LogWarning("[TelaCarregamento] Sem painel de loading; carregando sem tela de loading.");
            SceneManager.LoadScene(nomeCena);
            yield break;
        }

        painel.SetActive(true);
        float tempoInicioLegado = Time.realtimeSinceStartup;

        // Animação de "carregando..."
        var rotinaTexto = StartCoroutine(AnimarTextoCarregando());

        AsyncOperation asyncLegacy = SceneManager.LoadSceneAsync(nomeCena);
        if (asyncLegacy == null)
        {
            Debug.LogWarning($"[TelaCarregamento] Cena '{nomeCena}' não encontrada no Build Settings.");
            if (rotinaTexto != null) StopCoroutine(rotinaTexto);
            if (painel != null) painel.SetActive(false);
            yield break;
        }
        asyncLegacy.allowSceneActivation = false;

        while (!asyncLegacy.isDone)
        {
            float progresso = Mathf.Clamp01(asyncLegacy.progress / 0.9f);
            if (textoProgresso != null) textoProgresso.text = $"Progresso: {progresso * 100f:F0}%";

            if (asyncLegacy.progress >= 0.9f)
            {
                float tempoDecorrido = Time.realtimeSinceStartup - tempoInicioLegado;
                if (tempoDecorrido >= tempoMinimo)
                {
                    asyncLegacy.allowSceneActivation = true;
                }
            }

            yield return null;
        }

        if (rotinaTexto != null) StopCoroutine(rotinaTexto);
        if (textoProgresso != null) textoProgresso.text = "Concluído!";
        yield return new WaitForSecondsRealtime(0.3f);
        if (painel != null) painel.SetActive(false);
    }

    private IEnumerator AnimarTextoCarregando()
    {
        string[] frames = { "CARREGANDO", "CARREGANDO.", "CARREGANDO..", "CARREGANDO..." };
        int idx = 0;

        while (painel != null && painel.activeSelf)
        {
            if (textoStatus != null) textoStatus.text = frames[idx];
            idx = (idx + 1) % frames.Length;
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    public static void Carregar(string cena, float tempoMinimo = 1f)
    {
        ObterInstancia().CarregarCena(cena, tempoMinimo);
    }

    private static TelaCarregamento ObterInstancia()
    {
        if (Instancia == null)
        {
            var go = new GameObject("TelaCarregamento");
            Instancia = go.AddComponent<TelaCarregamento>();
        }
        return Instancia;
    }
}
}