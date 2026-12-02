using Game.Boards.Runtime;
using Match3.Items.Runtime;
using Project.Setup.Editor;
using UnityEditor;
using UnityEngine;

namespace Project.Art.Editor
{
    public static class ArtSetup
    {
        private const float TilePixelsPerUnit = 148f;
        private const float BackgroundPixelsPerUnit = 100f;
        private const string RocketHorizontalFile = "Fx-Rocket-Horizontal";
        private const string RocketVerticalFile = "Fx-Rocket-Vertical";
        private const string BombFile = "Fx-Bomb";
        private const string DiscoFile = "Fx-Disco";
        private const string CrateFile = "Tile-Crate";
        private const string CellFile = "Bg-Cell";

        private static readonly string[] TileFiles =
        {
            "Tile-Blue-Circle",
            "Tile-Orange-Square",
            "Tile-Green-Diamond",
            "Tile-Yellow-Star",
            "Tile-Pink-Heart",
            "Tile-Black-Triangle"
        };

        public static TileSprites Build()
        {
            var colors = new Sprite[TileFiles.Length];
            for (var i = 0; i < TileFiles.Length; i++)
            {
                colors[i] = SpriteImport.Configure($"{SetupPaths.KenneyTilesFolder}/{TileFiles[i]}.png", TilePixelsPerUnit, Vector4.zero);
            }

            var blockers = new Sprite[BlockerItem.MaxLayers];
            for (var layers = 1; layers <= BlockerItem.MaxLayers; layers++)
            {
                blockers[layers - 1] = Load(layers == 1 ? CrateFile : $"{CrateFile}-{layers}");
            }

            var backdrop = SpriteImport.Configure(SetupPaths.KenneyBackground, BackgroundPixelsPerUnit, Vector4.zero);

            var sprites = AssetUtility.LoadOrCreate<TileSprites>(SetupPaths.TileSprites);
            var serialized = new SerializedObject(sprites);
            var array = serialized.FindProperty("<Colors>k__BackingField");
            array.arraySize = colors.Length;
            for (var i = 0; i < colors.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = colors[i];
            }

            serialized.FindProperty("<RocketHorizontal>k__BackingField").objectReferenceValue = Load(RocketHorizontalFile);
            serialized.FindProperty("<RocketVertical>k__BackingField").objectReferenceValue = Load(RocketVerticalFile);
            serialized.FindProperty("<Bomb>k__BackingField").objectReferenceValue = Load(BombFile);
            serialized.FindProperty("<Disco>k__BackingField").objectReferenceValue = Load(DiscoFile);
            var blockerArray = serialized.FindProperty("<Blockers>k__BackingField");
            blockerArray.arraySize = blockers.Length;
            for (var i = 0; i < blockers.Length; i++)
            {
                blockerArray.GetArrayElementAtIndex(i).objectReferenceValue = blockers[i];
            }

            serialized.FindProperty("<Cell>k__BackingField").objectReferenceValue = Load(CellFile);
            serialized.FindProperty("<Backdrop>k__BackingField").objectReferenceValue = backdrop;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sprites);
            return sprites;
        }

        private static Sprite Load(string file)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SetupPaths.SpritesFolder}/{file}.png");
        }
    }
}
