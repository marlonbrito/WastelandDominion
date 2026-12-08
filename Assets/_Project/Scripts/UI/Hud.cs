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

        Canvas canvas;
        Font font;

        Text oilText;
        Text scrapText;
        Text powerText;
        Text unitCountText;
        Text selectionTitle;
        Text selectionInfo;
        Text queueText;
        Text toastText;
        Image toastPanel;

        RectTransform commandContent;
        Tab tab = Tab.Build;
        Building tabProducer;

        Minimap minimap;

        CanvasGroup endGroup;
        Text endTitle;
        Text endSubtitle;

        string toastMessage;
        float toastTimer;
        float warningTimer;
        Image warningFrame;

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
            BuildEndScreen();
            BuildWarningFrame();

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
                new Vector2(-14f, -86f), new Vector2(232f, 232f),
                new Color(0.72f, 0.47f, 0.16f, 0.35f));
            frame.GetComponent<Image>().raycastTarget = false;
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

            oilText = Label(bar, "PETRÓLEO 0", 22, TextAnchor.MiddleLeft, new Color(0.95f, 0.72f, 0.28f));
            SetRect(oilText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(470f, 0f), new Vector2(240f, 30f), new Vector2(0f, 0.5f));

            scrapText = Label(bar, "SUCATA 0", 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.78f, 0.8f));
            SetRect(scrapText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(700f, 0f), new Vector2(240f, 30f), new Vector2(0f, 0.5f));

            powerText = Label(bar, "ENERGIA 0", 22, TextAnchor.MiddleLeft, new Color(0.4f, 0.88f, 0.85f));
            SetRect(powerText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(930f, 0f), new Vector2(240f, 30f), new Vector2(0f, 0.5f));

            unitCountText = Label(bar, "UNIDADES 0", 20, TextAnchor.MiddleRight, Palette.UiText);
            SetRect(unitCountText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(300f, 30f), new Vector2(1f, 0.5f));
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

            selectionInfo = Label(selection, "", 16, TextAnchor.UpperLeft, Palette.UiText);
            SetRect(selectionInfo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -42f), new Vector2(402f, 112f), new Vector2(0f, 1f));
            selectionInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            selectionInfo.verticalOverflow = VerticalWrapMode.Truncate;

            // Queue panel.
            RectTransform queue = Panel(bar, "QueuePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 14f), new Vector2(460f, 162f), Palette.UiPanel);

            Text queueTitle = Label(queue, Strings.Production, 16, TextAnchor.UpperLeft, Palette.UiBorder);
            SetRect(queueTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-24f, 24f), new Vector2(0.5f, 1f));

            queueText = Label(queue, Strings.QueueEmpty, 15, TextAnchor.UpperLeft, Palette.UiTextDim);
            queueText.rectTransform.anchorMin = new Vector2(0f, 0f);
            queueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            queueText.rectTransform.offsetMin = new Vector2(12f, 10f);
            queueText.rectTransform.offsetMax = new Vector2(-12f, -34f);

            // Command panel with tabs.
            RectTransform commandPanel = Panel(bar, "CommandPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-586f, 14f), new Vector2(572f, 162f), Palette.UiPanel);

            AddButton(commandPanel, "CONSTRUIR", new Vector2(8f, 132f), new Vector2(120f, 24f), () => SetTab(Tab.Build));
            AddButton(commandPanel, "PRODUZIR", new Vector2(134f, 132f), new Vector2(120f, 24f), () => SetTab(Tab.Produce));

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
            RebuildCommands();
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

            RebuildCommands();
            UpdateSelectionPanel();
        }

        void RebuildCommands()
        {
            if (commandContent == null) return;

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
        }

        void BuildBuildButtons()
        {
            if (GameServices.Config == null) return;

            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(GameServices.Config.playerFaction, true);
            int column = 0;
            int row = 0;
            const float width = 178f;
            const float height = 34f;
            const float gap = 4f;

            for (int i = 0; i < definitions.Count; i++)
            {
                BuildingDefinition definition = definitions[i];

                string label = definition.displayName + "\n" + CostLabel(definition.oilCost, definition.scrapCost);
                int definitionIndex = i;
                Button button = AddButton(commandContent, label, new Vector2(column * (width + gap), -row * (height + gap)), new Vector2(width, height), () =>
                {
                    GameServices.Placer.Begin(definitions[definitionIndex]);
                });
                button.GetComponentInChildren<Text>().fontSize = 11;

                column++;
                if (column >= 3)
                {
                    column = 0;
                    row++;
                }
            }
        }

        void BuildProduceButtons()
        {
            Selector selector = GameServices.Selector;
            Building producer = selector != null ? selector.SelectedBuilding : null;

            if (producer == null)
            {
                Text hint = Label(commandContent, "Selecione uma fábrica ou quartel para produzir.", 16, TextAnchor.MiddleLeft, Palette.UiTextDim);
                SetRect(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 0f), new Vector2(0f, 100f), new Vector2(0f, 0f));
                hint.rectTransform.offsetMax = new Vector2(-4f, 100f);
                return;
            }

            int column = 0;
            for (int i = 0; i < producer.Definition.producesUnitIds.Count; i++)
            {
                UnitDefinition unit = GameDatabase.Unit(producer.Definition.producesUnitIds[i]);
                if (unit == null) continue;

                UnitDefinition captured = unit;
                string label = unit.displayName + "\n" + CostLabel(unit.oilCost, unit.scrapCost);
                Button button = AddButton(commandContent, label, new Vector2(column * 184f, 0f), new Vector2(178f, 78f), () =>
                {
                    GameServices.Player.Produce(captured);
                });
                button.GetComponentInChildren<Text>().fontSize = 14;
                column++;
            }

            if (producer.Queue.Count > 0)
            {
                int index = producer.Queue.Count - 1;
                Building capturedProducer = producer;
                Button cancel = AddButton(commandContent, "Cancelar última (" + producer.Queue[index].Definition.displayName + ")", new Vector2(0f, -84f), new Vector2(360f, 30f), () =>
                {
                    capturedProducer.CancelQueueItem(capturedProducer.Queue.Count - 1);
                });
                cancel.GetComponentInChildren<Text>().fontSize = 13;
            }
        }

        void Update()
        {
            RefreshResources();
            UpdateQueue();
            UpdateToast();
            UpdateWarning();
            HandleMinimapClick();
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
            oilText.text = Strings.Oil + "  " + economy.Oil;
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
                string status = building.Constructed ? "Operacional" : "Construindo " + Mathf.RoundToInt(building.BuildFraction * 100f) + "%";
                string info = "Integridade: " + Mathf.RoundToInt(building.HealthFraction * 100f) + "%\n" + status;

                if (building.IsProducer) info += "\nProdução: " + building.Definition.producesUnitIds.Count + " unidades";
                if (building.IsDefense) info += "\nAlcance: " + Mathf.RoundToInt(building.Definition.weapon.range) + " m";
                if (building.IsOilRig) info += "\n+25 petróleo / 5 s";

                selectionInfo.text = info;
                return;
            }

            if (selector.InspectedEnemy != null && selector.InspectedEnemy.IsAlive)
            {
                Unit enemy = selector.InspectedEnemy;
                selectionTitle.text = "INIMIGO — " + enemy.Definition.displayName;
                selectionInfo.text = Strings.FactionName(enemy.Faction) + "\nIntegridade: " + Mathf.RoundToInt(enemy.HealthFraction * 100f) + "%";
                return;
            }

            if (selector.SelectedUnits.Count == 0)
            {
                selectionTitle.text = Strings.NothingSelected;
                selectionInfo.text = Strings.HelpLine1 + "\n" + Strings.HelpLine2 + "\n" + Strings.HelpLine3 + "\n" + Strings.HelpLine4 + "\n" + Strings.HelpLine5;
                return;
            }

            selectionTitle.text = Strings.Selection + " — " + selector.SelectedUnits.Count + " unidade(s)";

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
            selectionInfo.text = summary + "Integridade média: " + Mathf.RoundToInt(fraction * 100f) + "%";
        }

        void UpdateQueue()
        {
            if (queueText == null) return;

            Selector selector = GameServices.Selector;
            Building producer = selector != null ? selector.SelectedBuilding : null;

            if (producer == null || !producer.IsProducer)
            {
                queueText.text = Strings.QueueEmpty;
                return;
            }

            if (producer.Queue.Count == 0)
            {
                queueText.text = "Pronto para produzir\n" + producer.Definition.displayName;
                return;
            }

            string text = "";
            for (int i = 0; i < producer.Queue.Count; i++)
            {
                ProductionOrder order = producer.Queue[i];
                int percent = Mathf.RoundToInt(order.Progress * 100f);
                text += order.Definition.displayName + " — " + percent + "%\n";
            }
            queueText.text = text;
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

        // ------------------------------------------------------------------ helpers

        static string CostLabel(int oil, int scrap)
        {
            if (scrap <= 0) return oil + " petróleo";
            return oil + " petróleo · " + scrap + " sucata";
        }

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

        static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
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

        Button AddButton(Transform parent, string label, Vector2 position, Vector2 size, Action onClick)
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

            Text text = Label(go.transform, label, 15, TextAnchor.MiddleCenter, Palette.UiText);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 2f);
            textRect.offsetMax = new Vector2(-4f, -2f);
            text.alignment = TextAnchor.MiddleCenter;

            return button;
        }
    }
}
