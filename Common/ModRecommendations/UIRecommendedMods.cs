using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Gamepad;

namespace PackBuilder.Common.ModRecommendations;

internal sealed record ModRecommendations(string ModName, List<string> Recommendations);

internal sealed class UIRecommendedMods(List<ModRecommendations> recommendations, bool shownVoluntarily) : UIState, IHaveBackButtonCommand
{
    private List<ModRecommendations> Recommendations => recommendations;
    private bool ShownVoluntarily => shownVoluntarily;

    public UIState? PreviousUIState { get; set; }

    private UITextPanel<LocalizedText>? backOrContinueButton; // UI.Back tModLoader.Continue
    private UITextPanel<LocalizedText>? ignoreButton; // Mods.PackBuilder.UI.RecommendedMods.IgnoreButton
    private UITextPanel<LocalizedText>? downloadOrEnableAllButton; // tModLoader.MBDownloadAll tModLoader.ModsEnableAll

    private int gotoMenu;
    private UIState? gotoState;

    public override void OnInitialize()
    {
        base.OnInitialize();

        var area = new UIElement();
        {
            area.Width = StyleDimension.FromPercent(0.8f);
            area.MaxWidth = UICommon.MaxPanelWidth;
            area.Top = StyleDimension.FromPixels(200);
            area.Height = StyleDimension.FromPixelsAndPercent(-200, 1f);
            area.HAlign = 0.5f;
        }

        var panel = new UIPanel();
        {
            panel.Width = StyleDimension.FromPercent(1f);
            panel.Height = StyleDimension.FromPixelsAndPercent(-100, 1f);
            panel.BackgroundColor = UICommon.MainPanelBackground;
        }
        area.Append(panel);

        var header = new UITextPanel<LocalizedText>(Language.GetText("Mods.PackBuilder.UI.RecommendsMods.UIHeader"), textScale: 0.8f, large: true);
        {
            header.HAlign = 0.5f;
            header.Top = StyleDimension.FromPixels(-35f);
            header.BackgroundColor = UICommon.DefaultUIBlue;
            header.WithPadding(15f);
        }
        area.Append(header);

        var messagePanel = new UIPanel();
        {
            messagePanel.Width = StyleDimension.Fill;
            messagePanel.Height = StyleDimension.FromPixels(80f);
        }
        panel.Append(messagePanel);

        var message = new UIText(Language.GetText("Mods.PackBuilder.UI.RecommendsMods.UIExplanation").WithFormatArgs(recommendations.Count));
        {
            message.Width = StyleDimension.Fill;
            message.Height = StyleDimension.Fill;
            message.IsWrapped = true;
            message.PaddingTop = 5f;
        }
        messagePanel.Append(message);

        // Bottom buttons
        {
            var buttons = new List<UITextPanel<LocalizedText>>();
            var testScale = 0.7f;
            if (shownVoluntarily)
            {
                backOrContinueButton = new UITextPanel<LocalizedText>(Language.GetText("UI.Back"), testScale, large: true);
                {
                    backOrContinueButton.OnLeftClick += ClickBack;
                }
                buttons.Add(backOrContinueButton);
            }
            else
            {
                testScale = 0.55f;

                backOrContinueButton = new UITextPanel<LocalizedText>(Language.GetText("Mods.PackBuilder.UI.RecommendsMods.AskLaterButton" /* "tModLoader.Continue" */), testScale, large: true);
                {
                    backOrContinueButton.OnLeftClick += ClickContinue;
                }
                buttons.Add(backOrContinueButton);

                ignoreButton = new UITextPanel<LocalizedText>(Language.GetText("Mods.PackBuilder.UI.RecommendsMods.IgnoreButton"), testScale, large: true);
                {
                    ignoreButton.OnLeftClick += ClickIgnore;
                }
                buttons.Add(ignoreButton);
            }

            downloadOrEnableAllButton = new UITextPanel<LocalizedText>(Language.GetText("tModLoader.MBDownloadAll"), testScale, large: true);
            {
                downloadOrEnableAllButton.OnLeftClick += ClickDownloadOrEnableAll;
            }
            buttons.Add(downloadOrEnableAllButton);

            var widthFactor = 1f / buttons.Count;
            var buttonIndex = 0;
            foreach (var button in buttons)
            {
                button.Width = StyleDimension.FromPixelsAndPercent(-6f, widthFactor);
                button.Height = StyleDimension.FromPixels(50f);
                button.VAlign = 1f;
                button.HAlign = buttonIndex / (float)(buttons.Count - 1);
                button.Top = StyleDimension.FromPixels(-45f);
                button.WithFadedMouseOver();
                area.Append(button);

                buttonIndex++;
            }
        }

        Append(area);
    }

    private void ClickIgnore(UIMouseEvent evt, UIElement listeningElement)
    {
    }

    private void ClickDownloadOrEnableAll(UIMouseEvent evt, UIElement listeningElement)
    {
    }

    private void ClickBack(UIMouseEvent evt, UIElement listeningElement)
    {
        HandleBackButtonUsage();
    }

    private void ClickContinue(UIMouseEvent evt, UIElement listeningElement)
    {
    }

    public override void OnActivate()
    {
        base.OnActivate();
    }

    public void Show(int backMenu, UIState? backState = null)
    {
        /*
        if (!Program.IsMainThread)
        {
            Main.QueueMainThreadAction(() => Show(backMenu, backState));
            return;
        }
        */

        gotoMenu = backMenu;
        gotoState = backState;

        Main.menuMode = MenuID.FancyUI;
        Main.MenuUI.SetState(this);
    }

    public void HandleBackButtonUsage()
    {
        SoundEngine.PlaySound(in SoundID.MenuOpen);

        Main.menuMode = gotoMenu;
        if (gotoState is not null)
        {
            Main.MenuUI.SetState(gotoState);
        }
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        base.DrawSelf(spriteBatch);
        UILinkPointNavigator.Shortcuts.BackButtonCommand = 7;
    }
}
