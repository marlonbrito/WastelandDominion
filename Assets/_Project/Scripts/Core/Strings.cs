namespace WastelandDominion.Core
{
    /// <summary>
    /// Every player facing string lives here (pt-BR). Keeping them in one place makes
    /// a future localisation pass trivial.
    /// </summary>
    public static class Strings
    {
        public const string GameTitle = "WASTELAND DOMINION";
        public const string GameSubtitle = "A ÚLTIMA GUERRA POR RECURSOS";

        // Resources
        public const string Oil = "PETRÓLEO";
        public const string Scrap = "SUCATA";
        public const string Power = "ENERGIA";
        public const string Units = "UNIDADES";

        // Panels
        public const string CommandCenter = "CENTRO DE COMANDO";
        public const string NothingSelected = "Nenhuma unidade selecionada";
        public const string Selection = "SELEÇÃO";
        public const string Production = "PRODUÇÃO";
        public const string QueueEmpty = "Fila vazia — selecione uma fábrica";

        // HUD 2.0
        public const string TabBuild = "CONSTRUIR";
        public const string TabProduce = "PRODUZIR";
        public const string Health = "Integridade";
        public const string AverageHealth = "Integridade média";
        public const string Operational = "Operacional";
        public const string Constructing = "Construindo";
        public const string QueueLabel = "Fila";
        public const string RangeLabel = "Alcance";
        public const string EnergyLabel = "Energia";
        public const string EnergyUnit = "energia";
        public const string ShortcutLabel = "Atalho";
        public const string TimeLabel = "Tempo";
        public const string RoleLabel = "Papel";
        public const string OilUnit = "óleo";
        public const string ScrapUnit = "suc";
        public const string SecondsUnit = "s";
        public const string ProduceHint = "Selecione uma fábrica ou quartel para produzir.";
        public const string ReadyToProduce = "Pronto para produzir";
        public const string EnemyPrefix = "INIMIGO";
        public const string UnitCountSuffix = "unidade(s)";
        public const string ProducesUnits = "Produz";
        public const string ProducesUnitsSuffix = "tipo(s) de unidade";
        public const string RoleScout = "Reconhecimento";
        public const string RoleTank = "Blindado";
        public const string RoleInfantry = "Infantaria";
        public const string RoleArtillery = "Artilharia";

        // Actions
        public const string BuildTower = "Torre de Defesa  (T)";
        public const string BuildOilRig = "Plataforma de Petróleo  (O)";
        public const string BuildFactory = "Fábrica de Veículos  (V)";
        public const string BuildBarracks = "Quartel  (B)";
        public const string BuildRefinery = "Refinaria  (R)";
        public const string BuildPower = "Estação de Energia  (P)";
        public const string Cancel = "Cancelar  (Esc)";
        public const string Produce = "Produzir";

        // Building placement
        public const string PlaceValid = "Posição válida — clique para construir";
        public const string PlaceInvalid = "Terreno inválido ou área ocupada";
        public const string PlaceCanceled = "Construção cancelada";
        public const string NothingBuilt = "Obrigatório: Quartel-General";
        public const string NotEnoughOil = "Petróleo insuficiente";
        public const string NotEnoughScrap = "Sucata insuficiente";
        public const string NotEnoughPower = "Energia insuficiente";
        public const string BuildingComplete = "Construção concluída";

        // Combat feedback
        public const string EnemySpotted = "Inimigo avistado";
        public const string BaseUnderAttack = "NOSSA BASE ESTÁ SOB ATAQUE!";
        public const string UnitLost = "Unidade perdida";
        public const string Victory = "VITÓRIA — a base inimiga caiu";
        public const string Defeat = "DERROTA — nossa base foi destruída";
        public const string GameOver = "FIM DA PARTIDA";
        public const string Restart = "Pressione F5 para reiniciar";

        // Help
        // Kept short on purpose: the selection panel is 402 px wide and ~112 px tall, so a
        // line that wraps pushes the ones below it out of view (this happened with the mute
        // hint). One line each, five lines total, fits without clipping.
        public const string HelpLine1 = "WASD move · borda move · roda zoom · meio gira";
        public const string HelpLine2 = "Clique seleciona · arraste = grupo · duplo = tipo";
        public const string HelpLine3 = "Dir. move/ataca · A+dir = atacar movendo";
        public const string HelpLine4 = "Ctrl+1..9 = grupo · 1..9 = chamar · F5 reinicia";
        public const string HelpLine5 = "H = base · M = ligar/desligar som";

        // Factions
        public const string Remnants = "OS REMANESCENTES";
        public const string Ascendants = "OS ASCENDENTES";

        public static string FactionName(FactionId faction)
        {
            return faction == FactionId.Remnants ? Remnants : Ascendants;
        }
    }
}
