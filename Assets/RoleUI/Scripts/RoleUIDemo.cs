using UnityEngine;

namespace RoleUI
{
    /// <summary>Coloque num GameObject vazio, escolha a tela e aperte Play para pré-visualizar.</summary>
    public class RoleUIDemo : MonoBehaviour
    {
        public enum Tela { Menu, Dialogo, Jornada, Fios, Compilacao, Carregando }
        public Tela tela = Tela.Dialogo;

        void Start()
        {
            switch (tela)
            {
                case Tela.Menu:
                    var m = RoleMenuUI.Criar(new[] { "Iniciar Jogo", "Continuar", "Configurações", "Créditos", "Sair" },
                        i => Debug.Log(RoleStrings.DemoMenuEscolheuItem + i));
                    m.aoCancelar = () => Debug.Log(RoleStrings.DemoMenuEsc);
                    m.Abrir();
                    break;
                case Tela.Dialogo:
                    RoleDialogueUI.Instancia.Mostrar("Funcionário",
                        "Olá! Para organizar as visitas, fale com o [[diretor no segundo andar]] e volte aqui com a confirmação.",
                        RoleTheme.Green);
                    break;
                case Tela.Jornada:
                    RoleJornadaHUD.Instancia.Atualizar("FALTAM 3 DE 3", "Converse com JP, Gleice e Rosy.",
                        new[] { new RoleAlvo("JP", false), new RoleAlvo("Gleice", false), new RoleAlvo("Rosy", false) }, 1, 4);
                    break;
                case Tela.Fios:
                    RoleWiresUI.Instancia.Abrir(() => Debug.Log(RoleStrings.DemoFiosConcluidoLog), () => Debug.Log(RoleStrings.DemoFiosCancelouLog));
                    break;
                case Tela.Compilacao:
                    RoleCompileUI.Instancia.Abrir(() => Debug.Log(RoleStrings.DemoCompilacaoConcluiuLog), () => Debug.Log(RoleStrings.DemoCompilacaoTempoEsgotadoLog), () => Debug.Log(RoleStrings.DemoCompilacaoCancelouLog));
                    break;
                case Tela.Carregando:
                    RoleLoadingUI.Instancia.Mostrar();
                    break;
            }
        }

        float _progresso;

        void Update()
        {
            if (tela == Tela.Carregando)
            {
                _progresso = Mathf.Repeat(_progresso + Time.deltaTime * .15f, 1.05f);
                RoleLoadingUI.Instancia.Definir(_progresso);
            }
            if (tela == Tela.Dialogo && RoleInput.Interagir() && RoleDialogueUI.Ativo)
            {
                if (RoleDialogueUI.Instancia.Avancar()) RoleDialogueUI.Instancia.Esconder();
            }
        }
    }
}
