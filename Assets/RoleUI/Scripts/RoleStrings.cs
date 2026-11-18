namespace RoleUI
{
    /// <summary>Textos fixos do kit RoleUI centralizados para fácil manutenção/localização.</summary>
    public static class RoleStrings
    {
        // Geral
        public const string DicaContinuarTecla = "E";
        public const string DicaContinuarAcao = "continuar";

        // Diálogo
        public const string MarcacaoDestaqueInicio = "<mark=#E8261C88>";
        public const string MarcacaoDestaqueFim = "</mark>";

        // HUD Jornada
        public const string JornadaTitulo = "JORNADA";
        public const string JornadaProgressoFormato = "{0} de {1} missões concluídas";

        // Menu
        public const string MenuTituloFallback = "ROLÊ\n<size=50%>NO CAMPUS</size>";
        public const string MenuDicaNavegarTecla = "W S";
        public const string MenuDicaNavegarAcao = "navega";
        public const string MenuDicaSelecionarTecla = "Enter";
        public const string MenuDicaSelecionarAcao = "seleciona";
        public const string MenuDicaAjustarTecla = "A D";
        public const string MenuDicaAjustarAcao = "ajusta";
        public const string MenuDicaFecharTecla = "Esc";
        public const string MenuDicaFecharAcao = "fecha";

        // Minijogo dos fios
        public const string FiosTitulo = "LIGUE OS 3 FIOS";
        public const string FiosCabecalhoFio = "FIO";
        public const string FiosCabecalhoTomada = "TOMADA";
        public const string FiosInstrucaoInicial = "Escolha o fio e a tomada da mesma cor e símbolo.";
        public const string FiosTomadaIncorreta = "Essa tomada não combina com o fio.";
        public const string FiosConcluido = "Tudo ligado!";
        public const string FiosAcertoParcial = "Boa! Falta ligar o resto.";
        public const string FiosDicaEscolherTecla = "A D";
        public const string FiosDicaEscolherAcao = "escolhe o fio";
        public const string FiosDicaLigarTecla = "1 2 3";
        public const string FiosDicaLigarAcao = "liga à tomada";
        public const string FiosDicaCancelarTecla = "Esc";
        public const string FiosDicaCancelarAcao = "cancela";

        // Minijogo de compilação
        public const string CompilacaoTitulo = "COMPILAÇÃO DO JOGO";
        public const string CompilacaoEtapaFormato = "ETAPA {0} DE {1}";
        public const string CompilacaoTempoFormato = "TEMPO {0}s";
        public const string CompilacaoInstrucao = "Complete o padrão com a cor que falta.";
        public const string CompilacaoCerto = "Certo!";
        public const string CompilacaoErradoFormato = "Cor errada! -{0}s";
        public const string CompilacaoTempoEsgotado = "Tempo esgotado!";
        public const string CompilacaoInterrogacao = "?";
        public const string CompilacaoDicaEscolherTecla = "1 a 5";
        public const string CompilacaoDicaEscolherAcao = "escolhe a cor";
        public const string CompilacaoDicaCancelarTecla = "Esc";
        public const string CompilacaoDicaCancelarAcao = "cancela";

        // Carregamento
        public const string CarregandoTituloPadrao = "CARREGANDO";
        public const string CarregandoProgressoFormato = "Progresso: {0}%";
        public static readonly string[] CarregandoDicasPadrao =
        {
            "Dica: aperte E para conversar com as pessoas do campus.",
            "Dica: Esc cancela os minijogos."
        };

        // Tema (logs)
        public const string TemaAvisoTmpSettings = "RoleUI: TMP Settings não encontrado (importe TMP Essentials). Usando fonte padrão do TMP.";
        public const string TemaAvisoFonteNaoEncontrada = "RoleUI: fonte '{0}' não encontrada em Resources/RoleUI. Usando a fonte padrão do TMP.";

        // Demo
        public const string DemoMenuEscolheuItem = "Escolheu o item ";
        public const string DemoMenuEsc = "Esc";
        public const string DemoFiosConcluidoLog = "Fios ligados!";
        public const string DemoFiosCancelouLog = "Cancelou";
        public const string DemoCompilacaoConcluiuLog = "Compilou!";
        public const string DemoCompilacaoTempoEsgotadoLog = "Tempo esgotado";
        public const string DemoCompilacaoCancelouLog = "Cancelou";
    }
}
