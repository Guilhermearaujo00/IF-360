# RoleUI — interfaces graffiti do Rolê no Campus (uGUI + TextMeshPro)

Seis telas prontas: **menu principal**, **diálogo**, **HUD da Jornada**, **minijogo dos fios**, **minijogo Compilação do Jogo** e **tela de carregamento**.
Tudo é montado por código (sem prefabs), com a paleta do logo: preto #0B0B0B, papel #F7F5EE, vermelho #E8261C, verde #00B33C e amarelo #FFD21F. O azul #3C8DFF só aparece como 5ª cor do minijogo de compilação.

## Instalação
1. Copie a pasta `Assets/RoleUI` para o seu projeto.
2. Importe o TextMeshPro se ainda não importou (Window > TextMeshPro > Import TMP Essential Resources).
3. Baixe no Google Fonts e coloque em `Assets/RoleUI/Resources/RoleUI/` (nomes exatos):
   - `PermanentMarker-Regular.ttf` (títulos e etiquetas)
   - `Rubik-Medium.ttf` (texto)
   Sem elas, o kit usa a fonte padrão do TMP. Confira se Ê, Ç e Ã aparecem.
4. Opcional: coloque o PNG do logo em `Resources/RoleUI/logo.png` (Texture Type: Sprite 2D and UI). O menu o usa no lugar do título em texto.
5. Teste: crie um GameObject vazio, adicione `RoleUIDemo`, escolha a tela e aperte Play.

## Como usar
```csharp
using RoleUI;

// Diálogo (a caixa só mostra; seu DialogueManager continua mandando)
RoleDialogueUI.Instancia.Mostrar("Funcionário",
    "Olá! Fale com o [[diretor no segundo andar]] e volte aqui.", RoleTheme.Green);
// ao apertar E:
if (RoleDialogueUI.Instancia.Avancar()) { /* próxima fala, ou: */ RoleDialogueUI.Instancia.Esconder(); }

// HUD da Jornada
RoleJornadaHUD.Instancia.Atualizar("FALTAM 3 DE 3", "Converse com JP, Gleice e Rosy.",
    new[] { new RoleAlvo("JP", false), new RoleAlvo("Gleice", false), new RoleAlvo("Rosy", false) }, 1, 4);

// Minijogo dos fios
RoleWiresUI.Instancia.Abrir(() => { /* concluiu */ }, () => { /* cancelou */ });

// Compilação do Jogo (3 etapas, 30 s cada, -3 s por erro; ajuste os campos públicos se quiser)
RoleCompileUI.Instancia.Abrir(() => { /* concluiu */ }, () => { /* tempo esgotou */ }, () => { /* cancelou */ });

// Tela de carregamento
RoleLoadingUI.Instancia.Carregar("NomeDaCena");           // troca de cena com a barra andando
// ou manual: Mostrar(); ... Definir(0.5f); ... Esconder();

// Menu
var menu = RoleMenuUI.Criar(new[] { "Iniciar Jogo", "Continuar", "Configurações", "Créditos", "Sair" },
    i => Debug.Log("Item " + i));
menu.aoCancelar = () => menu.Fechar();
menu.Abrir();
```
Cor da etiqueta por personagem: `Mostrar(nome, texto, RoleTheme.Red)` etc.

## Integração com o que você já tem
- `RoleDialogueUI.Ativo`, `RoleMenuUI.Ativo`, `RoleWiresUI.Ativo`, `RoleCompileUI.Ativo` e `RoleLoadingUI.Ativo` servem de guarda, como o `MinijogoFios.Ativo`.
- Menu e minijogos leem o teclado sozinhos (Input System novo ou antigo). Para ligar ao seu `PlayerInputActions`, desmarque `lerTeclado` e chame os métodos públicos.
- Os canvas são próprios (referência 1280x720). Ajuste o `sortingOrder` em `RoleUIKit.CriarCanvas` se preciso.

## Limites conhecidos
- O código passou por checagem de sintaxe, mas não foi compilado nem testado numa Unity real. Se houver erro, copie a mensagem do Console.
- O menu não tem suporte a mouse. O diálogo não lê teclado.
- Textos usam só caracteres comuns (sem setas ou símbolos), para não depender de glifos da fonte.
- O tempo e as etapas do minijogo de compilação (`tempoPorEtapa`, `etapas`, `penalidade`) são suposições minhas a partir do seu print. Ajuste para bater com as regras do seu `MinijogoCompilacao`.
- A tela de carregamento é opaca e fica acima das outras (sortingOrder 200), então não deixa o menu aparecer por baixo como no seu print.
