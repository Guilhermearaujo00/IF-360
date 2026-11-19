namespace IF360
{
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu de pausa acessível via ESC durante o gameplay.
/// Gerencia sub-menus (Configurações, Inventário) e pausa o jogo (Time.timeScale).
/// </summary>
public class MenuPausa : MenuBase
{
    public static MenuPausa Instancia { get; private set; }

    private TelaConfiguracoes telaConfig;
    private TelaInventario telaInventario;
    private bool subMenuAberto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarInstancia() => Instancia = null;

    protected override void Awake()
    {
        base.Awake();
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Instancia == this) Instancia = null;
    }

    protected override void OnAbrir()
    {
        // Pausa o jogo
        Time.timeScale = 0f;
        TravarJogador(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    protected override void OnFechar()
    {
        // Despausa o jogo
        Time.timeScale = 1f;
        TravarJogador(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        base.OnFechar();
        // Garante que sub-menus estão fechados
        if (telaConfig != null && telaConfig.Ativo) telaConfig.Fechar();
        if (telaInventario != null && telaInventario.Ativo) telaInventario.Fechar();
        subMenuAberto = false;
    }

    protected override void TratarCancelar()
    {
        // Sub-menu aberto: ele mesmo trata o ESC (fechando-se).
        if (subMenuAberto) return;

        // Menu de pausa aberto: fecha.
        if (ativo)
        {
            Fechar();
            return;
        }

        // Menu fechado: abre a pausa (somente no gameplay, não na cena Menu).
        if (SceneManager.GetActiveScene().name != "Menu")
        {
            Abrir();
        }
    }

    protected override void ConstruirConteudo()
    {
        itens.Clear();
        // Itens do menu pausa
        AdicionarItem("Continuar", Fechar);
        AdicionarItem("Configurações", AbrirConfiguracoes);
        AdicionarItem("Inventário", AbrirInventario);
        AdicionarItem("Menu Principal", VoltarMenuPrincipal);
        AdicionarItem("Sair do Jogo", SairJogo);
    }

    private void AbrirConfiguracoes()
    {
        if (telaConfig == null)
        {
            telaConfig = gameObject.AddComponent<TelaConfiguracoes>();
            telaConfig.UsarRoleUI = usarRoleUI;
            telaConfig.AoFechar += RestaurarAposSubMenu;
        }
        subMenuAberto = true;
        this.ativo = false; // Desativa navegação deste menu
        OcultarParaSubmenu();
        telaConfig.Abrir();
    }

    private void AbrirInventario()
    {
        if (telaInventario == null)
        {
            telaInventario = gameObject.AddComponent<TelaInventario>();
            telaInventario.UsarRoleUI = usarRoleUI;
            telaInventario.AoFechar += RestaurarAposSubMenu;
        }
        subMenuAberto = true;
        this.ativo = false;
        OcultarParaSubmenu();
        telaInventario.Abrir();
    }

    private void RestaurarAposSubMenu()
    {
        subMenuAberto = false;
        this.ativo = true;
        RestaurarDeSubmenu();
    }

    private void VoltarMenuPrincipal()
    {
        Time.timeScale = 1f;
        TravarJogador(false);
        SceneManager.LoadScene("Menu");
    }

    private void SairJogo()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

    private void TravarJogador(bool travar)
    {
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (player != null) player.TravarControle(travar);

        var camera = UnityEngine.Object.FindAnyObjectByType<CameraController>();
        if (camera != null) camera.TravarControle(travar);
    }

    /// <summary>
    /// Chamado externamente para alternar pausa (ex.: botão HUD futuro).
    /// </summary>
    public static void AlternarPausa()
    {
        if (Instancia == null) return;
        if (Instancia.ativo) Instancia.Fechar();
        else Instancia.Abrir();
    }
}
}