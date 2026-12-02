using System.Collections.Generic;
using System.IO;
using Game.Boards.Runtime;
using Game.Interface.Runtime;
using Project.Art.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Project.Setup.Editor
{
    public static class InterfaceSetup
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float MatchWidthOrHeight = 0.5f;
        private const float InterfacePixelsPerUnit = 128f;
        private const float ChipRounding = 2.4f;
        private const float BarRounding = 6f;
        private const float PanelScale = 1.4f;
        private const float ButtonScale = 2f;
        private const float EdgeMargin = 28f;
        private const float ScrollSensitivity = 40f;
        private const float BodyTracking = -8f;
        private const int FontSamplingSize = 90;
        private const int FontPadding = 9;
        private const int FontAtlasSize = 1024;
        private const string FontCharacters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~×·";
        private static readonly Vector4 KenneyBorder = new(24f, 32f, 24f, 24f);
        private static readonly Vector2 LevelCardSize = new(352f, 136f);
        private static readonly Vector2 LevelGridSpacing = new(16f, 16f);
        private static readonly Vector2 ActionButtonSize = new(200f, 60f);
        private static readonly Vector2 ProgressSize = new(280f, 12f);
        private static readonly Vector2 GoalIconSize = new(36f, 36f);

        public static void BuildAssets()
        {
            EnsureTextMeshPro();
            var theme = AssetUtility.LoadOrCreate<InterfaceTheme>(SetupPaths.InterfaceTheme);
            var serialized = new SerializedObject(theme);
            Assign(serialized, "HeadingFont", FontAsset(SetupPaths.HeadingFontSource, SetupPaths.HeadingFont));
            Assign(serialized, "BodyFont", FontAsset(SetupPaths.BodyFontSource, SetupPaths.BodyFont));
            Assign(serialized, "Panel", SpriteImport.Configure(SetupPaths.KenneyPanel, InterfacePixelsPerUnit, KenneyBorder));
            Assign(serialized, "ButtonIdle", SpriteImport.Configure(SetupPaths.KenneyButtonIdle, InterfacePixelsPerUnit, KenneyBorder));
            Assign(serialized, "ButtonActive", SpriteImport.Configure(SetupPaths.KenneyButtonActive, InterfacePixelsPerUnit, KenneyBorder));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            AssetUtility.EnsureFolder(SetupPaths.InterfacePrefabsFolder);
            BuildPlayerButton();
            BuildLevelCard();
            BuildGoalItem();
        }

        public static GameInterface BuildCanvas(TileSprites sprites)
        {
            var theme = Theme();
            var root = new GameObject("Interface", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = MatchWidthOrHeight;
            root.AddComponent<GraphicRaycaster>();
            var ui = root.AddComponent<GameInterface>();
            AssetUtility.SetReference(ui, "sprites", sprites);

            BuildHud(root.transform, ui, theme);
            BuildResult(root.transform, ui, theme);
            BuildMenu(root.transform, ui, theme, sprites);
            return ui;
        }

        private static void BuildMenu(Transform parent, GameInterface ui, InterfaceTheme theme, TileSprites sprites)
        {
            var menu = Stretch(Rect("Menu", parent));
            var scenery = Rect("Scenery", menu);
            scenery.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = scenery.gameObject.AddComponent<Image>();
            image.sprite = sprites.Backdrop;
            image.raycastTarget = true;
            var envelope = scenery.gameObject.AddComponent<AspectRatioFitter>();
            envelope.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            envelope.aspectRatio = sprites.Backdrop.rect.width / sprites.Backdrop.rect.height;
            var layout = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 48);
            layout.spacing = 10f;
            Controls(layout, true, false);

            Label(menu, "Title", InterfaceText.Title, 46f, theme.Text, true, TextAlignmentOptions.Left);
            Label(menu, "Subtitle", InterfaceText.Subtitle, 22f, theme.Muted, false, TextAlignmentOptions.Left);
            Spacer(menu, 12f);
            Label(menu, "PlayersLabel", InterfaceText.PlayersLabel, 18f, theme.Muted, true, TextAlignmentOptions.Left);
            var players = Rect("Players", menu);
            var row = players.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10f;
            Controls(row, false, false);
            Spacer(menu, 12f);
            Label(menu, "LevelsLabel", InterfaceText.LevelsLabel, 18f, theme.Muted, true, TextAlignmentOptions.Left);

            var scroll = Rect("Levels", menu);
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var viewport = Stretch(Rect("Viewport", scroll));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0f, 1f);
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = LevelCardSize;
            grid.spacing = LevelGridSpacing;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = ScrollSensitivity;
            scrollRect.viewport = viewport;
            scrollRect.content = content;

            AssetUtility.SetReference(ui, "menu", menu.gameObject);
            AssetUtility.SetReference(ui, "playerList", players);
            AssetUtility.SetReference(ui, "levelList", content);
            AssetUtility.SetReference(ui, "playerButtonPrefab", AssetDatabase.LoadAssetAtPath<PlayerButton>(SetupPaths.PlayerButtonPrefab));
            AssetUtility.SetReference(ui, "levelCardPrefab", AssetDatabase.LoadAssetAtPath<LevelCard>(SetupPaths.LevelCardPrefab));
        }

        private static void BuildHud(Transform parent, GameInterface ui, InterfaceTheme theme)
        {
            var hud = Stretch(Rect("Hud", parent));

            var info = Corner(Rect("LevelInfo", hud), new Vector2(0f, 1f), new Vector2(EdgeMargin, -EdgeMargin), Vector2.zero);
            Backdrop(info, theme.Panel, PanelScale, false);
            var infoLayout = info.gameObject.AddComponent<VerticalLayoutGroup>();
            infoLayout.padding = new RectOffset(24, 24, 16, 24);
            infoLayout.spacing = 8f;
            Controls(infoLayout, false, false);
            Fit(info);
            var levelName = Label(info, "LevelName", string.Empty, 30f, theme.Text, true, TextAlignmentOptions.Left);
            var chip = Chip(info, theme);

            var moves = Corner(Rect("Moves", hud), new Vector2(0.5f, 1f), new Vector2(0f, -EdgeMargin * 0.6f), new Vector2(160f, 118f));
            Backdrop(moves, theme.Panel, PanelScale, false);
            var movesLayout = moves.gameObject.AddComponent<VerticalLayoutGroup>();
            movesLayout.padding = new RectOffset(0, 0, 10, 20);
            movesLayout.childAlignment = TextAnchor.MiddleCenter;
            Controls(movesLayout, true, false);
            var movesValue = Label(moves, "Value", string.Empty, 48f, theme.Text, true, TextAlignmentOptions.Center);
            Label(moves, "Caption", InterfaceText.MovesLabel, 17f, theme.Muted, false, TextAlignmentOptions.Center);

            var goal = Corner(Rect("Goal", hud), Vector2.one, new Vector2(-EdgeMargin, -EdgeMargin), Vector2.zero);
            Backdrop(goal, theme.Panel, PanelScale, false);
            var goalLayout = goal.gameObject.AddComponent<VerticalLayoutGroup>();
            goalLayout.padding = new RectOffset(24, 24, 16, 24);
            goalLayout.spacing = 8f;
            goalLayout.childAlignment = TextAnchor.UpperRight;
            Controls(goalLayout, false, false);
            Fit(goal);
            var score = Label(goal, "Score", string.Empty, 26f, theme.Text, true, TextAlignmentOptions.Right);
            var goals = Rect("Goals", goal);
            var goalsLayout = goals.gameObject.AddComponent<HorizontalLayoutGroup>();
            goalsLayout.spacing = 16f;
            goalsLayout.childAlignment = TextAnchor.MiddleRight;
            Controls(goalsLayout, false, false);
            var track = Rect("Progress", goal);
            var trackSize = track.gameObject.AddComponent<LayoutElement>();
            trackSize.preferredWidth = ProgressSize.x;
            trackSize.preferredHeight = ProgressSize.y;
            Rounded(track, theme.Line, BarRounding, false);
            var fill = Stretch(Rect("Fill", track));
            Rounded(fill, theme.Accent, BarRounding, false);
            var player = Label(goal, "Player", string.Empty, 18f, theme.Muted, false, TextAlignmentOptions.Right);

            AssetUtility.SetReference(ui, "hud", hud.gameObject);
            AssetUtility.SetReference(ui, "levelName", levelName);
            AssetUtility.SetReference(ui, "levelChip", chip);
            AssetUtility.SetReference(ui, "moves", movesValue);
            AssetUtility.SetReference(ui, "score", score);
            AssetUtility.SetReference(ui, "goalList", goals);
            AssetUtility.SetReference(ui, "goalPrefab", AssetDatabase.LoadAssetAtPath<GoalItem>(SetupPaths.GoalItemPrefab));
            AssetUtility.SetReference(ui, "progressFill", fill);
            AssetUtility.SetReference(ui, "player", player);
        }

        private static void BuildResult(Transform parent, GameInterface ui, InterfaceTheme theme)
        {
            var result = Stretch(Rect("Result", parent));
            var shade = result.gameObject.AddComponent<Image>();
            shade.color = theme.Overlay;
            var card = Corner(Rect("Card", result), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            card.pivot = new Vector2(0.5f, 0.5f);
            Backdrop(card, theme.Panel, PanelScale, true);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(56, 56, 36, 48);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            Controls(layout, false, false);
            Fit(card);
            var title = Label(card, "Title", string.Empty, 40f, theme.Text, true, TextAlignmentOptions.Center);
            var details = Label(card, "Details", string.Empty, 22f, theme.Muted, false, TextAlignmentOptions.Center);
            Spacer(card, 8f);
            var buttons = Rect("Buttons", card);
            var row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 16f;
            Controls(row, false, false);
            var menuButton = ActionButton(buttons, "MenuButton", InterfaceText.Menu, theme.ButtonIdle, theme.Text, theme);
            var retryButton = ActionButton(buttons, "RetryButton", InterfaceText.Retry, theme.ButtonActive, theme.ActiveText, theme);

            AssetUtility.SetReference(ui, "result", result.gameObject);
            AssetUtility.SetReference(ui, "resultTitle", title);
            AssetUtility.SetReference(ui, "resultDetails", details);
            AssetUtility.SetReference(ui, "retryButton", retryButton);
            AssetUtility.SetReference(ui, "menuButton", menuButton);
        }

        private static void BuildPlayerButton()
        {
            var theme = Theme();
            var root = Rect("PlayerButton", null);
            var background = Backdrop(root, theme.ButtonIdle, ButtonScale, true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = theme.Tint();
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 12, 18);
            layout.childAlignment = TextAnchor.MiddleCenter;
            Controls(layout, false, false);
            var label = Label(root, "Label", string.Empty, 19f, theme.Text, true, TextAlignmentOptions.Center);
            var view = root.gameObject.AddComponent<PlayerButton>();
            AssetUtility.SetReference(view, "button", button);
            AssetUtility.SetReference(view, "background", background);
            AssetUtility.SetReference(view, "label", label);
            AssetUtility.SetReference(view, "theme", theme);
            Save(root, SetupPaths.PlayerButtonPrefab);
        }

        private static void BuildLevelCard()
        {
            var theme = Theme();
            var root = Rect("LevelCard", null);
            root.sizeDelta = LevelCardSize;
            var background = Kenney(root, theme.Panel, PanelScale, true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = theme.Tint();
            var title = Label(root, "Title", string.Empty, 21f, theme.Text, true, TextAlignmentOptions.TopLeft);
            Corner(title.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -16f), new Vector2(320f, 30f));
            var details = Label(root, "Details", string.Empty, 17f, theme.Muted, false, TextAlignmentOptions.TopLeft);
            details.textWrappingMode = TextWrappingModes.Normal;
            Corner(details.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -48f), new Vector2(316f, 44f));
            var chip = Chip(root, theme);
            Corner((RectTransform)chip.transform, Vector2.zero, new Vector2(16f, 22f), Vector2.zero);
            Fit((RectTransform)chip.transform);
            var view = root.gameObject.AddComponent<LevelCard>();
            AssetUtility.SetReference(view, "button", button);
            AssetUtility.SetReference(view, "title", title);
            AssetUtility.SetReference(view, "details", details);
            AssetUtility.SetReference(view, "chip", chip);
            Save(root, SetupPaths.LevelCardPrefab);
        }

        private static void BuildGoalItem()
        {
            var theme = Theme();
            var root = Rect("GoalItem", null);
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Controls(layout, false, false);
            var iconRect = Rect("Icon", root);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var size = iconRect.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = GoalIconSize.x;
            size.preferredHeight = GoalIconSize.y;
            var count = Label(root, "Count", string.Empty, 24f, theme.Text, true, TextAlignmentOptions.Left);
            var view = root.gameObject.AddComponent<GoalItem>();
            AssetUtility.SetReference(view, "icon", icon);
            AssetUtility.SetReference(view, "count", count);
            AssetUtility.SetReference(view, "theme", theme);
            Save(root, SetupPaths.GoalItemPrefab);
        }

        private static DifficultyChip Chip(Transform parent, InterfaceTheme theme)
        {
            var root = Rect("Chip", parent);
            var rect = Stretch(Rect("Background", root));
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Rounded(rect, theme.Chip, ChipRounding, false);
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 4, 4);
            layout.childAlignment = TextAnchor.MiddleCenter;
            Controls(layout, false, false);
            var label = Label(root, "Label", string.Empty, 16f, theme.Muted, true, TextAlignmentOptions.Center);
            var chip = root.gameObject.AddComponent<DifficultyChip>();
            AssetUtility.SetReference(chip, "label", label);
            AssetUtility.SetReference(chip, "theme", theme);
            return chip;
        }

        private static Button ActionButton(Transform parent, string name, string text, Sprite sprite, Color textColor, InterfaceTheme theme)
        {
            var root = Rect(name, parent);
            var background = Backdrop(root, sprite, ButtonScale, true);
            var size = root.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = ActionButtonSize.x;
            size.preferredHeight = ActionButtonSize.y;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = theme.Tint();
            var label = Label(root, "Label", text, 20f, textColor, true, TextAlignmentOptions.Center);
            Stretch(label.rectTransform).offsetMin = new Vector2(0f, 6f);
            return button;
        }

        private static TMP_Text Label(Transform parent, string name, string text, float size, Color color, bool heading, TextAlignmentOptions alignment)
        {
            var rect = Rect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var theme = Theme();
            label.font = heading ? theme.HeadingFont : theme.BodyFont;
            label.text = text;
            label.fontSize = size;
            label.characterSpacing = heading ? 0f : BodyTracking;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static Image Rounded(RectTransform rect, Color color, float rounding, bool raycast)
        {
            var image = Kenney(rect, AssetDatabase.LoadAssetAtPath<Sprite>(SetupPaths.PanelSprite), rounding, raycast);
            image.color = color;
            return image;
        }

        private static Image Kenney(RectTransform rect, Sprite sprite, float scale, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = scale;
            image.raycastTarget = raycast;
            return image;
        }

        private static Image Backdrop(RectTransform parent, Sprite sprite, float scale, bool raycast)
        {
            var rect = Stretch(Rect("Background", parent));
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return Kenney(rect, sprite, scale, raycast);
        }

        private static void Fit(RectTransform rect)
        {
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void Assign(SerializedObject serialized, string property, Object value)
        {
            serialized.FindProperty($"<{property}>k__BackingField").objectReferenceValue = value;
        }

        private static TMP_FontAsset FontAsset(string sourcePath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            var asset = TMP_FontAsset.CreateFontAsset(source, FontSamplingSize, FontPadding, GlyphRenderMode.SDFAA, FontAtlasSize, FontAtlasSize, AtlasPopulationMode.Dynamic, false);
            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = $"{asset.name} Material";
            asset.atlasTexture.name = $"{asset.name} Atlas";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            asset.TryAddCharacters(FontCharacters, out var missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning($"{asset.name} has no glyphs for: {missing}");
            }

            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            asset.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void Spacer(Transform parent, float height)
        {
            Rect("Spacer", parent).gameObject.AddComponent<LayoutElement>().minHeight = height;
        }

        private static void Controls(HorizontalOrVerticalLayoutGroup layout, bool expandWidth, bool expandHeight)
        {
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = expandWidth;
            layout.childForceExpandHeight = expandHeight;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent != null)
            {
                rect.SetParent(parent, false);
            }

            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Corner(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static InterfaceTheme Theme()
        {
            return AssetDatabase.LoadAssetAtPath<InterfaceTheme>(SetupPaths.InterfaceTheme);
        }

        private static void Save(RectTransform root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
        }

        private static void EnsureTextMeshPro()
        {
            if (AssetDatabase.LoadMainAssetAtPath(SetupPaths.TextMeshProSettings) != null)
            {
                return;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(SetupPaths.UguiPackage);
            AssetDatabase.ImportPackage($"{package.resolvedPath}/{SetupPaths.TextMeshProEssentials}", false);
            AssetDatabase.Refresh();
        }
    }
}
