using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WastelandDominion.Audio;
using WastelandDominion.Buildings;
using WastelandDominion.Core;
using WastelandDominion.Units;

namespace WastelandDominion.UI
{
    /// <summary>In-game interface, pt-BR. Built entirely from code so the scene stays empty.</summary>
    public class Hud : MonoBehaviour
    {
        enum Tab
        {
            Build,
            Produce
        }

        /// <summary>One clickable command card, kept so affordability can be refreshed each frame.</summary>
        class CommandCard
        {
            public Button Button;
            public Text Name;
            public Text OilLabel;
            public Text ScrapLabel;
            public int Oil;
            public int Scrap;
        }

        /// <summary>One row in the production queue with its own progress bar and cancel button.</summary>
        class QueueRow
        {
            public RectTransform Root;
            public Text Name;
            public RectTransform Fill;
            public Text Percent;
            public Button Cancel;
        }

        // Card geometry: four columns fit seven buildings in two rows inside the command panel.
        const float CardWidth = 136f;
        const float CardHeight = 58f;
        const float CardGap = 4f;
        const int CardsPerRow = 4;

        const float UnitCardWidth = 170f;
        const float UnitCardHeight = 72f;
        const float UnitCardGap = 6f;

        Canvas canvas;
        Font font;

        Text oilText;
        Text scrapText;
        Text powerText;
        Text unitCountText;
        Text selectionTitle;
        Text selectionInfo;
        RectTransform selectionHealthBack;
        RectTransform selectionHealthFill;
        Image selectionHealthFillImage;
        Text queueText;
        Text toastText;
        Image toastPanel;

        RectTransform commandContent;
        RectTransform queuePanel;
        Button buildTabButton;
        Button produceTabButton;
        Text buildTabText;
        Text produceTabText;

        readonly List<CommandCard> commandCards = new List<CommandCard>();
        readonly List<QueueRow> queueRows = new List<QueueRow>();
        int queueSignature;

        Tab tab = Tab.Build;
        Building tabProducer;

        Minimap minimap;

        RectTransform tooltip;
        CanvasGroup tooltipGroup;
        Text tooltipTitle;
        Text tooltipBody;
        bool tooltipVisible;

        CanvasGroup endGroup;
        Text endTitle;
        Text endSubtitle;

        string toastMessage;
        float toastTimer;
        float warningTimer;
        Image warningFrame;
        float selectionTimer;

        /// <summary>Exposed for the runtime smoke test.</summary>
        public int CommandCardCount { get { return commandCards.Count; } }
        public int QueueRowCount { get { return queueRows.Count; } }
        public bool TooltipVisible { get { return tooltipVisible; } }

        public void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Segoe UI", 18);

            GameObject canvasObject = new GameObject("HUD");
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();
            BuildTopBar();
            BuildBottomBar();
            BuildMinimap();
            BuildToast();
            BuildWarningFrame();
            BuildTooltip();
            BuildEndScreen();

            RefreshResources();
            RefreshSelection();
        }

        void BuildMinimap()
        {
            // Sits above the command panel, on the right edge, clear of the bottom bar.
            minimap = gameObject.AddComponent<Minimap>();
            minimap.Build(canvas.transform, new Vector2(-14f, -86f), new Vector2(232f, 232f));

            RectTransform frame = Panel(canvas.transform, "MinimapFrame",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-10f, -82f), new Vector2(240f, 240f),
                new Color(0.72f, 0.47f, 0.16f, 0.55f));
            frame.GetComponent<Image>().raycastTarget = false;
            // Panel() leaves the default centred pivot, which would push this rect off-screen.
            frame.pivot = new Vector2(1f, 1f);
            frame.anchoredPosition = new Vector2(-10f, -82f);
            frame.sizeDelta = new Vector2(240f, 240f);
            // Frame must sit behind the minimap image, not on top of it.
            frame.SetSiblingIndex(canvas.transform.childCount - 1);
            minimap.Rect.SetSiblingIndex(canvas.transform.childCount - 1);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;

            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        void BuildTopBar()
        {
            RectTransform bar = Panel(canvas.transform, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 74f), Palette.UiBackground);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;

            Text title = Label(bar, Strings.GameTitle, 26, TextAnchor.MiddleLeft, Palette.UiBorder);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(420f, 44f), new Vector2(0f, 0.5f));

            Text subtitle = Label(bar, Strings.GameSubtitle, 12, TextAnchor.MiddleLeft, Palette.UiTextDim);
            SetRect(subtitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, -22f), new Vector2(420f, 20f), new Vector2(0f, 0.5f));

            oilText = Label(bar, Strings.Oil + " 0", 22, TextAnchor.MiddleLeft, new Color(0.95f, 0.72f, 0.28f));
            SetRect(oilText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(470f, 0f), new Vector2(300f, 30f), new Vector2(0f, 0.5f));

            scrapText = Label(bar, Strings.Scrap + " 0", 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.78f, 0.8f));
            SetRect(scrapText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(760f, 0f), new Vector2(260f, 30f), new Vector2(0f, 0.5f));

            powerText = Label(bar, Strings.Power + " 0", 22, TextAnchor.MiddleLeft, new Color(0.4f, 0.88f, 0.85f));
            SetRect(powerText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1010f, 0f), new Vector2(260f, 30f), new Vector2(0f, 0.5f));

            unitCountText = Label(bar, Strings.Units + " 0", 20, TextAnchor.MiddleRight, Palette.UiText);
            SetRect(unitCountText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(320f, 30f), new Vector2(1f, 0.5f));
        }

        void BuildBottomBar()
        {
            // NOTE: Panel() already places the rect through offsetMin/offsetMax, so pivots and
            // anchors must not be reassigned afterwards (that silently shifts the whole panel).
            RectTransform bar = Panel(canvas.transform, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 190f), Palette.UiBackground);

            // Selection panel.
            RectTransform selection = Panel(bar, "SelectionPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(430f, 162f), Palette.UiPanel);

            selectionTitle = Label(selection, Strings.NothingSelected, 20, TextAnchor.UpperLeft, Palette.UiBorder);
            SetRect(selectionTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(402f, 26f), new Vector2(0f, 1f));

            selectionHealthBack = Box(selection, "HealthBack", new Vector2(0f, 1f), new Vector2(14f, -40f), new Vector2(402f, 6f), new Color(0.06f, 0.05f, 0.04f, 1f));
            selectionHealthFill = LeftFill(selectionHealthBack, "HealthFill", Palette.UiGood, 402f);
            selectionHealthFillImage = selectionHealthFill.GetComponent<Image>();

            selectionInfo = Label(selection, "", 16, TextAnchor.UpperLeft, Palette.UiText);
            SetRect(selectionInfo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -52f), new Vector2(402f, 102f), new Vector2(0f, 1f));
            selectionInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            selectionInfo.verticalOverflow = VerticalWrapMode.Truncate;

            // Queue panel.
            queuePanel = Panel(bar, "QueuePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 14f), new Vector2(460f, 162f), Palette.UiPanel);

            Text queueTitle = Label(queuePanel, Strings.Production, 16, TextAnchor.UpperLeft, Palette.UiBorder);
            SetRect(queueTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-24f, 24f), new Vector2(0.5f, 1f));

            queueText = Label(queuePanel, Strings.QueueEmpty, 15, TextAnchor.UpperLeft, Palette.UiTextDim);
            queueText.rectTransform.anchorMin = new Vector2(0f, 0f);
            queueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            queueText.rectTransform.offsetMin = new Vector2(12f, 10f);
            queueText.rectTransform.offsetMax = new Vector2(-12f, -34f);

            // Command panel with tabs.
            RectTransform commandPanel = Panel(bar, "CommandPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-586f, 14f), new Vector2(572f, 162f), Palette.UiPanel);

            buildTabButton = AddButton(commandPanel, Strings.TabBuild, new Vector2(8f, -6f), new Vector2(120f, 24f), () => SetTab(Tab.Build));
            produceTabButton = AddButton(commandPanel, Strings.TabProduce, new Vector2(134f, -6f), new Vector2(120f, 24f), () => SetTab(Tab.Produce));
            buildTabText = buildTabButton.GetComponentInChildren<Text>();
            produceTabText = produceTabButton.GetComponentInChildren<Text>();

            commandContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            commandContent.SetParent(commandPanel, false);
            commandContent.anchorMin = new Vector2(0f, 0f);
            commandContent.anchorMax = new Vector2(1f, 0f);
            commandContent.pivot = new Vector2(0f, 0f);
            commandContent.offsetMin = new Vector2(8f, 6f);
            commandContent.offsetMax = new Vector2(-8f, 126f);
        }

        void BuildToast()
        {
            RectTransform panel = Panel(canvas.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-320f, -96f), new Vector2(640f, 44f), new Color(0.1f, 0.08f, 0.06f, 0.9f));
            toastPanel = panel.GetComponent<Image>();

            toastText = Label(panel, "", 20, TextAnchor.MiddleCenter, Palette.UiText);
            SetRect(toastText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            toastText.rectTransform.offsetMin = new Vector2(10f, 4f);
            toastText.rectTransform.offsetMax = new Vector2(-10f, -4f);

            toastPanel.color = new Color(0.1f, 0.08f, 0.06f, 0f);
            toastText.color = new Color(1f, 1f, 1f, 0f);
        }

        void BuildWarningFrame()
        {
            RectTransform frame = Panel(canvas.transform, "WarningFrame", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.8f, 0.1f, 0.05f, 0f));
            warningFrame = frame.GetComponent<Image>();
            warningFrame.raycastTarget = false;
        }

        void BuildTooltip()
        {
            tooltip = Panel(canvas.transform, "Tooltip", new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(340f, 194f), new Color(0.06f, 0.05f, 0.04f, 0.97f));
            tooltip.pivot = new Vector2(0f, 0f);
            tooltip.GetComponent<Image>().raycastTarget = false;

            tooltipGroup = tooltip.gameObject.AddComponent<CanvasGroup>();
            tooltipGroup.alpha = 0f;
            tooltipGroup.blocksRaycasts = false;
            tooltipGroup.interactable = false;

            Box(tooltip, "Accent", new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(340f, 3f), Palette.UiBorder);

            tooltipTitle = Label(tooltip, "", 17, TextAnchor.UpperLeft, Palette.UiBorder);
            SetRect(tooltipTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(316f, 24f), new Vector2(0f, 1f));

            tooltipBody = Label(tooltip, "", 13, TextAnchor.UpperLeft, Palette.UiText);
            SetRect(tooltipBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -38f), new Vector2(316f, 146f), new Vector2(0f, 1f));
            tooltipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipBody.verticalOverflow = VerticalWrapMode.Truncate;

            tooltipVisible = false;
        }

        void BuildEndScreen()
        {
            RectTransform overlay = Panel(canvas.transform, "EndScreen", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.02f, 0.86f));
            endGroup = overlay.gameObject.AddComponent<CanvasGroup>();
            endGroup.alpha = 0f;
            endGroup.blocksRaycasts = false;
            endGroup.interactable = false;

            endTitle = Label(overlay, "", 64, TextAnchor.MiddleCenter, Palette.UiBorder);
            SetRect(endTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-500f, 40f), new Vector2(1000f, 100f), new Vector2(0.5f, 0.5f));

            endSubtitle = Label(overlay, "", 24, TextAnchor.MiddleCenter, Palette.UiText);
            SetRect(endSubtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-500f, -50f), new Vector2(1000f, 60f), new Vector2(0.5f, 0.5f));
        }

        public void ShowEndScreen(bool victory)
        {
            if (endGroup == null) return;
            HideTooltip();
            endGroup.alpha = 1f;
            endTitle.text = victory ? Strings.Victory : Strings.Defeat;
            endTitle.color = victory ? new Color(0.55f, 0.9f, 0.45f) : new Color(0.95f, 0.35f, 0.3f);
            endSubtitle.text = Strings.GameOver + "\n" + Strings.Restart;
            toastTimer = 0f;
        }

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            toastMessage = message;
            toastTimer = 3.2f;
        }

        /// <summary>Toast for a rejected action: same visual, plus a negative sound cue.</summary>
        public void ToastError(string message)
        {
            Toast(message);
            Sfx.Denied();
        }

        public void FlashWarning()
        {
            warningTimer = 1.4f;
        }

        void SetTab(Tab targetTab)
        {
            tab = targetTab;
            UpdateTabs();
            RebuildCommands();
        }

        /// <summary>Shows the build cards without dropping the current selection (used by the smoke test).</summary>
        public void ShowBuildTab()
        {
            SetTab(Tab.Build);
        }

        public void RefreshSelection()
        {
            Selector selector = GameServices.Selector;
            if (selector == null) return;

            if (selector.SelectedBuilding != null && selector.SelectedBuilding.IsProducer)
            {
                tab = Tab.Produce;
                tabProducer = selector.SelectedBuilding;
            }
            else if (tabProducer != null && (selector.SelectedBuilding == null || !selector.SelectedBuilding.IsProducer))
            {
                tab = Tab.Build;
                tabProducer = null;
            }

            UpdateTabs();
            RebuildCommands();
            UpdateSelectionPanel();
        }

        void UpdateTabs()
        {
            if (buildTabText == null) return;
            bool buildActive = tab == Tab.Build;

            buildTabText.color = buildActive ? Palette.UiBorder : Palette.UiTextDim;
            produceTabText.color = buildActive ? Palette.UiTextDim : Palette.UiBorder;

            SetButtonBase(buildTabButton, buildActive);
            SetButtonBase(produceTabButton, !buildActive);
        }

        static void SetButtonBase(Button button, bool active)
        {
            if (button == null) return;
            Color normal = active ? new Color(0.42f, 0.31f, 0.16f, 1f) : new Color(0.18f, 0.15f, 0.12f, 1f);
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.selectedColor = normal;
            button.colors = colors;
            button.GetComponent<Image>().color = normal;
        }

        void RebuildCommands()
        {
            if (commandContent == null) return;

            HideTooltip();
            commandCards.Clear();

            for (int i = commandContent.childCount - 1; i >= 0; i--)
            {
                Destroy(commandContent.GetChild(i).gameObject);
            }

            if (tab == Tab.Produce)
            {
                BuildProduceButtons();
            }
            else
            {
                BuildBuildButtons();
            }

            UpdateCommandCards();
        }

        void BuildBuildButtons()
        {
            if (GameServices.Config == null) return;

            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(GameServices.Config.playerFaction, true);
            Color accent = Palette.FactionAccent(GameServices.Config.playerFaction);

            for (int i = 0; i < definitions.Count; i++)
            {
                BuildingDefinition definition = definitions[i];
                int column = i % CardsPerRow;
                int row = i / CardsPerRow;

                BuildingDefinition captured = definition;
                string tip = BuildingTooltip(definition);
                CreateCard(
                    definition.displayName,
                    ShortName(definition.kind),
                    null,
                    UiIcons.Building(definition.kind),
                    Shortcut(definition.kind),
                    accent,
                    definition.oilCost,
                    definition.scrapCost,
                    definition.buildTime,
                    new Vector2(column * (CardWidth + CardGap), -row * (CardHeight + CardGap)),
                    new Vector2(CardWidth, CardHeight),
                    tip,
                    () => { if (GameServices.Placer != null) GameServices.Placer.Begin(captured); });
            }
        }

        void BuildProduceButtons()
        {
            Selector selector = GameServices.Selector;
            Building producer = selector != null ? selector.SelectedBuilding : null;

            if (producer == null)
            {
                Text hint = Label(commandContent, Strings.ProduceHint, 16, TextAnchor.MiddleLeft, Palette.UiTextDim);
                SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -40f), new Vector2(-8f, 60f), new Vector2(0f, 1f));
                hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }

            Color accent = Palette.FactionAccent(producer.Faction);
            for (int i = 0; i < producer.Definition.producesUnitIds.Count; i++)
            {
                UnitDefinition unit = GameDatabase.Unit(producer.Definition.producesUnitIds[i]);
                if (unit == null) continue;

                int column = i % 3;
                int row = i / 3;
                UnitDefinition captured = unit;
                string tip = UnitTooltip(unit);
                CreateCard(
                    unit.displayName,
                    unit.displayName,
                    RoleName(unit.role),
                    UiIcons.Unit(unit.role),
                    null,
                    accent,
                    unit.oilCost,
                    unit.scrapCost,
                    unit.buildTime,
                    new Vector2(column * (UnitCardWidth + UnitCardGap), -row * (UnitCardHeight + UnitCardGap)),
                    new Vector2(UnitCardWidth, UnitCardHeight),
                    tip,
                    () => { if (GameServices.Player != null) GameServices.Player.Produce(captured); });
            }
        }

        /// <summary>
        /// Command card: accent strip, icon pictogram, short name, cost in oil/scrap (coloured
        /// per resource), build time and hotkey. Hovering opens a tooltip with the full name,
        /// description and stats.
        /// </summary>
        void CreateCard(string fullName, string title, string subtitle, Sprite iconSprite, string hotkey, Color accent,
            int oil, int scrap, float time, Vector2 position, Vector2 size, string tooltipBody, Action onClick)
        {
            CommandCard card = new CommandCard();
            card.Oil = oil;
            card.Scrap = scrap;

            Button button = CreateButton(commandContent, position, size, onClick);
            card.Button = button;

            Box(button.transform, "Accent", new Vector2(0f, 1f), Vector2.zero, new Vector2(size.x, 3f), accent);

            RectTransform icon = Box(button.transform, "Icon", new Vector2(0f, 1f), new Vector2(7f, -(size.y - 26f) * 0.5f), new Vector2(26f, 26f), accent);
            RectTransform pictogram = Box(icon, "Glyph", new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(20f, 20f), new Color(0.10f, 0.08f, 0.06f));
            pictogram.GetComponent<Image>().sprite = iconSprite;

            bool tall = size.y >= 68f;

            card.Name = Label(button.transform, title, 13, TextAnchor.MiddleLeft, Palette.UiText);
            SetRect(card.Name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -5f), new Vector2(size.x - 46f, 18f), new Vector2(0f, 1f));
            card.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            card.Name.verticalOverflow = VerticalWrapMode.Truncate;

            if (tall && !string.IsNullOrEmpty(subtitle))
            {
                Text role = Label(button.transform, subtitle, 11, TextAnchor.MiddleLeft, Palette.UiTextDim);
                SetRect(role.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -23f), new Vector2(size.x - 46f, 14f), new Vector2(0f, 1f));
            }

            float costY = tall ? -39f : -26f;
            card.OilLabel = Label(button.transform, oil + " " + Strings.OilUnit, 12, TextAnchor.MiddleLeft, OilColor);
            SetRect(card.OilLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, costY), new Vector2(60f, 15f), new Vector2(0f, 1f));

            if (scrap > 0)
            {
                card.ScrapLabel = Label(button.transform, scrap + " " + Strings.ScrapUnit, 12, TextAnchor.MiddleLeft, ScrapColor);
                SetRect(card.ScrapLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(98f, costY), new Vector2(40f, 15f), new Vector2(0f, 1f));
            }

            string timeLabel = time.ToString("0.#") + " " + Strings.SecondsUnit
                + (string.IsNullOrEmpty(hotkey) ? "" : "   ·   " + hotkey);
            Text clock = Label(button.transform, timeLabel, 11, TextAnchor.MiddleLeft, Palette.UiTextDim);
            float clockY = tall ? -56f : -42f;
            SetRect(clock.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, clockY), new Vector2(size.x - 46f, 13f), new Vector2(0f, 1f));

            AddHover(button.gameObject, () => ShowTooltip(fullName, tooltipBody), HideTooltip);
            commandCards.Add(card);
        }

        void UpdateCommandCards()
        {
            Economy economy = GameServices.Economy;
            if (economy == null) return;

            bool unlimited = GameServices.Config != null && GameServices.Config.unlimitedResources;

            for (int i = 0; i < commandCards.Count; i++)
            {
                CommandCard card = commandCards[i];
                bool oilOk = unlimited || economy.Oil >= card.Oil;
                bool scrapOk = unlimited || economy.Scrap >= card.Scrap;
                bool affordable = oilOk && scrapOk;

                if (card.OilLabel != null) card.OilLabel.color = oilOk ? OilColor : Palette.UiBad;
                if (card.ScrapLabel != null) card.ScrapLabel.color = scrapOk ? ScrapColor : Palette.UiBad;
                if (card.Name != null) card.Name.color = affordable ? Palette.UiText : Palette.UiTextDim;
            }
        }

        static readonly Color OilColor = new Color(0.95f, 0.72f, 0.28f);
        static readonly Color ScrapColor = new Color(0.75f, 0.78f, 0.8f);

        // ------------------------------------------------------------------ tooltip

        void AddHover(GameObject target, Action enter, Action exit)
        {
            EventTrigger trigger = target.AddComponent<EventTrigger>();

            EventTrigger.Entry onEnter = new EventTrigger.Entry();
            onEnter.eventID = EventTriggerType.PointerEnter;
            onEnter.callback.AddListener(_ => enter());
            trigger.triggers.Add(onEnter);

            EventTrigger.Entry onExit = new EventTrigger.Entry();
            onExit.eventID = EventTriggerType.PointerExit;
            onExit.callback.AddListener(_ => exit());
            trigger.triggers.Add(onExit);
        }

        /// <summary>Opens the command tooltip at the pointer. Public so the smoke test can assert it.</summary>
        public void ShowTooltip(string title, string body)
        {
            if (tooltipGroup == null) return;
            tooltipTitle.text = title;
            tooltipBody.text = body;
            tooltipGroup.alpha = 1f;
            tooltipVisible = true;
            UpdateTooltipPosition();
        }

        public void HideTooltip()
        {
            if (tooltipGroup == null) return;
            tooltipGroup.alpha = 0f;
            tooltipVisible = false;
        }

        void UpdateTooltipPosition()
        {
            if (!tooltipVisible || tooltip == null) return;

            Vector2 mouse = Input.mousePosition;
            float width = tooltip.sizeDelta.x;
            float height = tooltip.sizeDelta.y;
            float x = Mathf.Clamp(mouse.x + 18f, 0f, Mathf.Max(0f, Screen.width - width));
            float y = Mathf.Clamp(mouse.y + 18f, 0f, Mathf.Max(0f, Screen.height - height));
            tooltip.position = new Vector3(x, y, 0f);
        }

        // ------------------------------------------------------------------ per-frame

        void Update()
        {
            RefreshResources();
            UpdateCommandCards();
            UpdateQueue();
            UpdateSelectionTimer();
            UpdateToast();
            UpdateWarning();
            UpdateTooltipPosition();
            HandleMinimapClick();
        }

        void UpdateSelectionTimer()
        {
            selectionTimer -= Time.deltaTime;
            if (selectionTimer > 0f) return;
            selectionTimer = 0.2f;
            UpdateSelectionPanel();
        }

        void HandleMinimapClick()
        {
            if (minimap == null) return;
            if (!Input.GetMouseButtonDown(0)) return;
            if (GameServices.MatchOver) return;

            Canvas source = canvas;
            Camera uiCamera = source != null && source.renderMode != RenderMode.ScreenSpaceOverlay
                ? source.worldCamera
                : null;

            minimap.TryFocusAt(Input.mousePosition, uiCamera);
        }

        /// <summary>True when the pointer sits over the minimap; other systems skip the click.</summary>
        public static bool PointerOverMinimap(Vector2 screenPosition)
        {
            return Minimap.PointerOverMinimap(screenPosition);
        }

        void RefreshResources()
        {
            if (GameServices.Economy == null || oilText == null) return;

            Economy economy = GameServices.Economy;
            MatchConfig config = GameServices.Config;

            string oil = Strings.Oil + "  " + economy.Oil;
            if (config != null)
            {
                int perCycle = Mathf.RoundToInt(economy.OilRigs * config.OilIncomePerRig * economy.IncomeMultiplier);
                if (perCycle > 0)
                {
                    oil += "   +" + perCycle + "/" + Mathf.RoundToInt(config.IncomeInterval) + "s";
                }
            }
            oilText.text = oil;

            scrapText.text = Strings.Scrap + "  " + economy.Scrap;

            int balance = economy.PowerBalance;
            powerText.text = Strings.Power + "  " + (balance >= 0 ? "+" : "") + balance;
            powerText.color = balance >= 0 ? new Color(0.4f, 0.88f, 0.85f) : new Color(0.95f, 0.45f, 0.35f);

            int units = 0;
            for (int i = 0; i < UnitRegistry.Units.Count; i++)
            {
                Unit unit = UnitRegistry.Units[i];
                if (unit != null && unit.IsAlive && unit.IsPlayerOwned) units++;
            }
            unitCountText.text = Strings.Units + "  " + units;
        }

        void UpdateSelectionPanel()
        {
            Selector selector = GameServices.Selector;
            if (selector == null) return;

            if (selector.SelectedBuilding != null)
            {
                Building building = selector.SelectedBuilding;
                selectionTitle.text = building.Definition.displayName;
                string status = building.Constructed
                    ? Strings.Operational
                    : Strings.Constructing + " " + Mathf.RoundToInt(building.BuildFraction * 100f) + "%";
                string info = Strings.Health + ": " + Mathf.RoundToInt(building.HealthFraction * 100f) + "%\n" + status;

                if (building.IsProducer) info += "\n" + Strings.QueueLabel + ": " + building.Queue.Count + "/" + Building.MaxQueue;
                if (building.IsDefense) info += "\n" + Strings.RangeLabel + ": " + Mathf.RoundToInt(building.Definition.weapon.range) + " m";
                if (building.IsOilRig)
                {
                    MatchConfig config = GameServices.Config;
                    int perCycle = config != null ? Mathf.RoundToInt(config.OilIncomePerRig) : 25;
                    int interval = config != null ? Mathf.RoundToInt(config.IncomeInterval) : 5;
                    info += "\n+" + perCycle + " " + Strings.OilUnit + " / " + interval + " " + Strings.SecondsUnit;
                }
                if (building.Definition.powerOutput > 0) info += "\n+" + building.Definition.powerOutput + " " + Strings.EnergyUnit;
                if (building.Definition.powerCost > 0) info += "\n-" + building.Definition.powerCost + " " + Strings.EnergyUnit;

                selectionInfo.text = info;
                ShowHealth(building.HealthFraction);
                return;
            }

            if (selector.InspectedEnemy != null && selector.InspectedEnemy.IsAlive)
            {
                Unit enemy = selector.InspectedEnemy;
                selectionTitle.text = Strings.EnemyPrefix + " — " + enemy.Definition.displayName;
                selectionInfo.text = Strings.FactionName(enemy.Faction) + "\n" + Strings.Health + ": "
                    + Mathf.RoundToInt(enemy.HealthFraction * 100f) + "%";
                ShowHealth(enemy.HealthFraction);
                return;
            }

            if (selector.SelectedUnits.Count == 0)
            {
                selectionTitle.text = Strings.NothingSelected;
                selectionInfo.text = Strings.HelpLine1 + "\n" + Strings.HelpLine2 + "\n" + Strings.HelpLine3 + "\n" + Strings.HelpLine4 + "\n" + Strings.HelpLine5;
                HideHealth();
                return;
            }

            selectionTitle.text = Strings.Selection + " — " + selector.SelectedUnits.Count + " " + Strings.UnitCountSuffix;

            Dictionary<string, int> counts = new Dictionary<string, int>();
            float totalHealth = 0f;
            float totalMax = 0f;
            for (int i = 0; i < selector.SelectedUnits.Count; i++)
            {
                Unit unit = selector.SelectedUnits[i];
                if (unit == null || !unit.IsAlive) continue;
                string name = unit.Definition.displayName;
                if (counts.ContainsKey(name)) counts[name]++;
                else counts[name] = 1;
                totalHealth += unit.Health;
                totalMax += unit.MaxHealth;
            }

            string summary = "";
            foreach (KeyValuePair<string, int> pair in counts)
            {
                summary += pair.Value + "x " + pair.Key + "\n";
            }

            float fraction = totalMax > 0f ? totalHealth / totalMax : 0f;
            selectionInfo.text = summary + Strings.AverageHealth + ": " + Mathf.RoundToInt(fraction * 100f) + "%";
            ShowHealth(fraction);
        }

        void ShowHealth(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (selectionHealthBack != null) selectionHealthBack.gameObject.SetActive(true);
            if (selectionHealthFill == null) return;

            selectionHealthFill.gameObject.SetActive(true);
            selectionHealthFill.sizeDelta = new Vector2(402f * fraction, 0f);

            if (selectionHealthFillImage != null)
            {
                selectionHealthFillImage.color = fraction > 0.55f ? Palette.UiGood
                    : fraction > 0.25f ? new Color(0.95f, 0.72f, 0.28f)
                    : Palette.UiBad;
            }
        }

        void HideHealth()
        {
            if (selectionHealthBack != null) selectionHealthBack.gameObject.SetActive(false);
            if (selectionHealthFill != null) selectionHealthFill.gameObject.SetActive(false);
        }

        void UpdateQueue()
        {
            if (queuePanel == null) return;

            Selector selector = GameServices.Selector;
            Building producer = selector != null ? selector.SelectedBuilding : null;

            if (producer == null || !producer.IsProducer)
            {
                queueText.enabled = true;
                queueText.text = Strings.QueueEmpty;
                RebuildQueueRows(null);
                return;
            }

            int signature = QueueSignature(producer);
            if (signature != queueSignature)
            {
                queueSignature = signature;
                RebuildQueueRows(producer);
            }

            if (producer.Queue.Count == 0)
            {
                queueText.enabled = true;
                queueText.text = Strings.ReadyToProduce + "\n" + producer.Definition.displayName;
                return;
            }

            queueText.enabled = false;

            for (int i = 0; i < queueRows.Count && i < producer.Queue.Count; i++)
            {
                ProductionOrder order = producer.Queue[i];
                QueueRow row = queueRows[i];
                float progress = Mathf.Clamp01(order.Progress);

                if (row.Fill != null) row.Fill.sizeDelta = new Vector2(200f * progress, 0f);
                if (row.Percent != null) row.Percent.text = Mathf.RoundToInt(progress * 100f) + "%";
                if (row.Name != null) row.Name.color = i == 0 ? Palette.UiBorder : Palette.UiTextDim;
            }
        }

        int QueueSignature(Building producer)
        {
            int hash = producer.GetInstanceID();
            for (int i = 0; i < producer.Queue.Count; i++)
            {
                UnitDefinition definition = producer.Queue[i].Definition;
                hash = hash * 31 + (definition != null ? definition.id.GetHashCode() : 0);
            }
            return hash;
        }

        void RebuildQueueRows(Building producer)
        {
            for (int i = 0; i < queueRows.Count; i++)
            {
                if (queueRows[i].Root != null) Destroy(queueRows[i].Root.gameObject);
            }
            queueRows.Clear();

            if (producer == null) return;

            for (int i = 0; i < producer.Queue.Count; i++)
            {
                ProductionOrder order = producer.Queue[i];
                QueueRow row = new QueueRow();

                row.Root = new GameObject("QueueRow", typeof(RectTransform)).GetComponent<RectTransform>();
                row.Root.SetParent(queuePanel, false);
                row.Root.anchorMin = new Vector2(0f, 1f);
                row.Root.anchorMax = new Vector2(0f, 1f);
                row.Root.pivot = new Vector2(0f, 1f);
                row.Root.anchoredPosition = new Vector2(6f, -34f - i * 24f);
                row.Root.sizeDelta = new Vector2(446f, 22f);

                string unitName = order.Definition != null ? order.Definition.displayName : "?";
                row.Name = Label(row.Root, unitName, 12, TextAnchor.MiddleLeft, Palette.UiTextDim);
                SetRect(row.Name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(140f, 22f), new Vector2(0f, 1f));
                row.Name.horizontalOverflow = HorizontalWrapMode.Overflow;

                RectTransform bar = Box(row.Root, "Bar", new Vector2(0f, 1f), new Vector2(146f, -5f), new Vector2(200f, 12f), new Color(0.06f, 0.05f, 0.04f, 1f));
                row.Fill = LeftFill(bar, "Fill", Palette.FactionAccent(producer.Faction), 200f);

                row.Percent = Label(row.Root, "0%", 11, TextAnchor.MiddleRight, Palette.UiTextDim);
                SetRect(row.Percent.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(350f, 0f), new Vector2(48f, 22f), new Vector2(0f, 1f));

                int index = i;
                Building captured = producer;
                row.Cancel = CreateButton(row.Root, new Vector2(402f, -2f), new Vector2(40f, 18f), () =>
                {
                    captured.CancelQueueItem(index);
                });
                Text close = Label(row.Cancel.transform, "X", 11, TextAnchor.MiddleCenter, Palette.UiText);
                Stretch(close.rectTransform);

                queueRows.Add(row);
            }
        }

        void UpdateToast()
        {
            if (toastPanel == null) return;

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                float alpha = Mathf.Clamp01(toastTimer > 0.4f ? 1f : toastTimer / 0.4f);
                toastPanel.color = new Color(0.1f, 0.08f, 0.06f, 0.9f * alpha);
                toastText.text = toastMessage;
                toastText.color = new Color(1f, 1f, 1f, alpha);
            }
            else
            {
                toastPanel.color = new Color(0.1f, 0.08f, 0.06f, 0f);
                toastText.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        void UpdateWarning()
        {
            if (warningFrame == null) return;

            if (warningTimer > 0f)
            {
                warningTimer -= Time.deltaTime;
                float pulse = Mathf.Abs(Mathf.Sin(warningTimer * 7f));
                warningFrame.color = new Color(0.85f, 0.15f, 0.08f, 0.22f * pulse);
            }
            else
            {
                warningFrame.color = new Color(0.85f, 0.15f, 0.08f, 0f);
            }
        }

        // ------------------------------------------------------------------ labels

        static string CostLabel(int oil, int scrap)
        {
            if (scrap <= 0) return oil + " " + Strings.OilUnit;
            return oil + " " + Strings.OilUnit + " · " + scrap + " " + Strings.ScrapUnit;
        }

        static string BuildingTooltip(BuildingDefinition definition)
        {
            string body = definition.description + "\n\n" + CostLabel(definition.oilCost, definition.scrapCost)
                + "\n" + Strings.TimeLabel + ": " + definition.buildTime.ToString("0.#") + " " + Strings.SecondsUnit;

            if (definition.powerCost > 0) body += "  ·  " + Strings.EnergyLabel + ": -" + definition.powerCost;
            if (definition.powerOutput > 0) body += "  ·  " + Strings.EnergyLabel + ": +" + definition.powerOutput;
            if (definition.IsDefense) body += "\n" + Strings.RangeLabel + ": " + Mathf.RoundToInt(definition.weapon.range) + " m";
            if (definition.IsProducer) body += "\n" + Strings.ProducesUnits + " " + definition.producesUnitIds.Count + " " + Strings.ProducesUnitsSuffix;

            body += "\n" + Strings.ShortcutLabel + ": " + Shortcut(definition.kind);
            return body;
        }

        static string UnitTooltip(UnitDefinition unit)
        {
            string body = unit.description + "\n\n" + CostLabel(unit.oilCost, unit.scrapCost)
                + "\n" + Strings.TimeLabel + ": " + unit.buildTime.ToString("0.#") + " " + Strings.SecondsUnit;

            if (unit.powerCost > 0) body += "  ·  " + Strings.EnergyLabel + ": -" + unit.powerCost;
            body += "\n" + Strings.RoleLabel + ": " + RoleName(unit.role);
            return body;
        }

        static string RoleName(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Scout: return Strings.RoleScout;
                case UnitRole.Tank: return Strings.RoleTank;
                case UnitRole.Infantry: return Strings.RoleInfantry;
                case UnitRole.Artillery: return Strings.RoleArtillery;
                default: return role.ToString();
            }
        }

        static string ShortName(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.OilRig: return "Petróleo";
                case BuildingKind.Refinery: return "Refinaria";
                case BuildingKind.VehicleFactory: return "Fábrica";
                case BuildingKind.Barracks: return "Quartel";
                case BuildingKind.PowerStation: return "Energia";
                case BuildingKind.DefenseTower: return "Torre";
                case BuildingKind.HeavyTurret: return "Torre Pesada";
                default: return kind.ToString();
            }
        }

        /// <summary>Matches the shortcuts in PlayerController (T O V B R P Y).</summary>
        static string Shortcut(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.DefenseTower: return "T";
                case BuildingKind.OilRig: return "O";
                case BuildingKind.VehicleFactory: return "V";
                case BuildingKind.Barracks: return "B";
                case BuildingKind.Refinery: return "R";
                case BuildingKind.PowerStation: return "P";
                case BuildingKind.HeavyTurret: return "Y";
                default: return "-";
            }
        }

        // ------------------------------------------------------------------ helpers

        RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMin + size;

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;

            return rect;
        }

        /// <summary>Top-left anchored box, pivot at its top-left corner. Used for icons and bars.</summary>
        RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            return rect;
        }

        /// <summary>Horizontal fill bar anchored to the left edge; resize sizeDelta.x to fill.</summary>
        RectTransform LeftFill(Transform parent, string name, Color color, float fullWidth)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(fullWidth, 0f);

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            return rect;
        }

        static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        Text Label(Transform parent, string value, int size, TextAnchor anchor, Color color)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        Button CreateButton(Transform parent, Vector2 position, Vector2 size, Action onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.color = new Color(0.22f, 0.18f, 0.13f, 1f);

            Button button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.22f, 0.18f, 0.13f, 1f);
            colors.highlightedColor = new Color(0.38f, 0.29f, 0.17f, 1f);
            colors.pressedColor = new Color(0.55f, 0.38f, 0.18f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.14f, 0.13f, 0.12f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                Sfx.Click();
                onClick();
            });

            return button;
        }

        Button AddButton(Transform parent, string label, Vector2 position, Vector2 size, Action onClick)
        {
            Button button = CreateButton(parent, position, size, onClick);

            Text text = Label(button.transform, label, 15, TextAnchor.MiddleCenter, Palette.UiText);
            Stretch(text.rectTransform);
            if (text.rectTransform.offsetMin == Vector2.zero)
            {
                text.rectTransform.offsetMin = new Vector2(4f, 2f);
                text.rectTransform.offsetMax = new Vector2(-4f, -2f);
            }

            return button;
        }
    }
}
