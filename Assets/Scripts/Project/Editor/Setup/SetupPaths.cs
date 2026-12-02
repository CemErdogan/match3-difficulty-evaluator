namespace Project.Setup.Editor
{
    public static class SetupPaths
    {
        public const string LevelsFolder = "Assets/Levels";
        public const string SettingsFolder = "Assets/Settings/Game";
        public const string PrefabsFolder = "Assets/Prefabs/Agents";
        public const string GamePrefabsFolder = "Assets/Prefabs/Game";
        public const string SpritesFolder = "Assets/Sprites/Game";
        public const string ScenesFolder = "Assets/Scenes";
        public const string ModelsFolder = "Assets/Models";
        public const string GameSettings = SettingsFolder + "/GameSettings.asset";
        public const string LevelCatalog = SettingsFolder + "/LevelCatalog.asset";
        public const string TileSprites = SettingsFolder + "/TileSprites.asset";
        public const string ViewSettings = SettingsFolder + "/ViewSettings.asset";
        public const string AgentTiers = SettingsFolder + "/AgentTierCatalog.asset";
        public const string CheckpointCatalog = SettingsFolder + "/CheckpointCatalog.asset";
        public const string CheckpointsFolder = ModelsFolder + "/Checkpoints";
        public const string ValidationScene = ScenesFolder + "/Validation.unity";
        public const string DemonstrationScene = ScenesFolder + "/Demonstrations.unity";
        public const string AgentPrefab = PrefabsFolder + "/Agent-Match3.prefab";
        public const string TilePrefab = GamePrefabsFolder + "/Tile.prefab";
        public const string CellPrefab = GamePrefabsFolder + "/Cell.prefab";
        public const string InterfacePrefabsFolder = "Assets/Prefabs/Interface";
        public const string InterfaceTheme = SettingsFolder + "/InterfaceTheme.asset";
        public const string PanelSprite = SpritesFolder + "/Ui-Panel.png";
        public const string KenneyFolder = "Assets/Art/Kenney";
        public const string KenneyTilesFolder = KenneyFolder + "/Tiles";
        public const string KenneyBackground = KenneyFolder + "/Backgrounds/Background-Forest.png";
        public const string KenneyPanel = KenneyFolder + "/Interface/Panel.png";
        public const string KenneyButtonIdle = KenneyFolder + "/Interface/Button-Grey.png";
        public const string KenneyButtonActive = KenneyFolder + "/Interface/Button-Blue.png";
        public const string HeadingFontSource = KenneyFolder + "/Fonts/KenneyFuture.ttf";
        public const string BodyFontSource = KenneyFolder + "/Fonts/KenneyFutureNarrow.ttf";
        public const string HeadingFont = KenneyFolder + "/Fonts/KenneyFuture SDF.asset";
        public const string BodyFont = KenneyFolder + "/Fonts/KenneyFutureNarrow SDF.asset";
        public const string PlayerButtonPrefab = InterfacePrefabsFolder + "/PlayerButton.prefab";
        public const string LevelCardPrefab = InterfacePrefabsFolder + "/LevelCard.prefab";
        public const string GoalItemPrefab = InterfacePrefabsFolder + "/GoalItem.prefab";
        public const string TextMeshProSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string TextMeshProEssentials = "Package Resources/TMP Essential Resources.unitypackage";
        public const string UguiPackage = "Packages/com.unity.ugui";
        public const string TrainingScene = ScenesFolder + "/Training.unity";
        public const string MainScene = ScenesFolder + "/Main.unity";
        public const string EvaluationScene = ScenesFolder + "/Evaluation.unity";
        public const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        public const string MenuRoot = "Match3/";
    }
}
