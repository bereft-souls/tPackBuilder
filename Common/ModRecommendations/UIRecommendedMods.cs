using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;
using Terraria.ModLoader.UI.ModBrowser;
using Terraria.Social.Steam;
using Terraria.UI;
using Terraria.UI.Chat;
using Terraria.UI.Gamepad;

namespace PackBuilder.Common.ModRecommendations;

internal sealed record RecommendingMod(string InternalName, string DisplayName, Version Version, Asset<Texture2D>? Icon)
{
    public static RecommendingMod FromMod(Mod mod)
    {
        return new RecommendingMod(mod.Name, mod.DisplayName, mod.Version, mod.SmallModIcon ?? mod.ModIcon);
    }

    public static RecommendingMod FromLocalMod(LocalMod mod)
    {
        return new RecommendingMod(mod.Name, mod.DisplayName, mod.Version, GetIcon(mod));
        
        static Asset<Texture2D>? GetIcon(LocalMod mod)
        {
            using var _ = mod.modFile.Open();

            if (ModLoader.GetModIcon(mod.modFile, "icon_small.png", iconSize: 30) is { } smallIcon)
            {
                return smallIcon;
            }

            return ModLoader.GetModIcon(mod.modFile);
        }
    }
}

internal sealed record ModRecommendations(RecommendingMod Mod, List<string> Recommendations);

internal sealed class UIRecommendedMods(List<ModRecommendations> recommendations, bool shownVoluntarily) : UIState, IHaveBackButtonCommand
{
    private sealed class VisibilityToggle : UIElement
    {
        private static Asset<Texture2D> OnIcon => TextureAssets.InventoryTickOn;
        private static Asset<Texture2D> OffIcon => TextureAssets.InventoryTickOff;

        private readonly LocalizedText onHoverText;
        private readonly LocalizedText offHoverText;
        private readonly Func<bool> getter;
        private readonly Action<bool> setter;

        public VisibilityToggle(LocalizedText onHoverText, LocalizedText offHoverText, Func<bool> getter, Action<bool> setter)
        {
            this.onHoverText = onHoverText;
            this.offHoverText = offHoverText;
            this.getter = getter;
            this.setter = setter;

            Width.Set(20f, 0f);
            Height.Set(18f, 0f);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            SoundEngine.PlaySound(in SoundID.MenuTick);
            setter(!getter());
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            var dims = GetDimensions();
            var center = dims.Center();
            var opacity = IsMouseHovering ? 1f : 0.75f;
            var texture = getter() ? OnIcon.Value : OffIcon.Value;
            {
                spriteBatch.Draw(texture, center, null, Color.White * opacity, 0f, texture.Size() / 2f, 1f, SpriteEffects.None, 0f);
            }

            if (IsMouseHovering)
            {
                UICommon.TooltipMouseText((getter() ? onHoverText : offHoverText).ToString());
            }
        }

        public static VisibilityToggle Recommender(string modName)
        {
            return new VisibilityToggle(
                Language.GetText("Mods.PackBuilder.UI.RecommendsMods.IgnoreRecommender"),
                Language.GetText("Mods.PackBuilder.UI.RecommendsMods.ShowRecommender"),
                () => !IgnoredRecommendations.IsIgnoredRecommender(modName),
                v => IgnoredRecommendations.SetIgnoredRecommender(modName, !v)
            );
        }

        public static VisibilityToggle Recommended(string modName)
        {
            return new VisibilityToggle(
                Language.GetText("Mods.PackBuilder.UI.RecommendsMods.IgnoreRecommended"),
                Language.GetText("Mods.PackBuilder.UI.RecommendsMods.ShowRecommended"),
                () => !IgnoredRecommendations.IsIgnoredRecommendation(modName),
                v => IgnoredRecommendations.SetIgnoredRecommendation(modName, !v)
            );
        }
    }

    private sealed class ModHeader : UIElement
    {
        private readonly RecommendingMod mod;

        public ModHeader(RecommendingMod mod)
        {
            this.mod = mod;

            Width.Set(0f, 1f);
            Height.Set(30f, 0f);

            var toggle = VisibilityToggle.Recommender(mod.InternalName);
            {
                toggle.HAlign = 1f;
                toggle.Top.Set(2f, 0f);
            }
            Append(toggle);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            var dims = GetDimensions();

            var smallIcon = mod.Icon ?? ModContent.Request<Texture2D>("PackBuilder/Assets/Textures/UI/SmallIcon_Unknown");
            {
                spriteBatch.Draw(smallIcon.Value, new Rectangle((int)dims.X, (int)dims.Y, 30, 30), Color.White);
            }

            var text = $"{mod.DisplayName} v{mod.Version}";
            {
                var pos = new Vector2(dims.X + 30f + 6f, dims.Y + 2f);
                ChatManager.DrawColorCodedStringWithShadow(spriteBatch, FontAssets.MouseText.Value, text, pos, Color.White, 0f, Vector2.Zero, Vector2.One);
            }

            /*
            var divider = ModContent.Request<Texture2D>("Terraria/Images/UI/CharCreation/Separator1");
            var dividerColor = new Color(89, 116, 213, 255) * 0.9f);
            */
            var divider = UICommon.DividerTexture;
            var dividerColor = Color.White;
            {
                var pos = new Vector2(dims.X + 30f + 6f, dims.Y + dims.Height - 6f);
                var destination = new Rectangle((int)pos.X, (int)pos.Y, (int)dims.Width - (int)(pos.X - dims.X), 4);
                spriteBatch.Draw(divider.Value, destination, dividerColor);
            }
        }
    }

    private sealed record RecommendedMod(string InternalName, string DisplayName, Asset<Texture2D>? Icon, ModDownloadItem? DownloadItem = null)
    {
        // Need to handle this stuff manually to avoid deadlocks since
        // tModLoader's utilities are asynchronous.
        private static readonly HttpClient icon_client = new();
        private static readonly Dictionary<string, Asset<Texture2D>> icon_cache = [];

        public static RecommendedMod FromLocalMod(LocalMod localMod)
        {
            using var _ = localMod.modFile.Open();
            return new RecommendedMod(localMod.Name, $"{localMod.DisplayName} v{localMod.Version}", ModLoader.GetModIcon(localMod.modFile));
        }

        public static RecommendedMod FromUnknown(string modName)
        {
            return new RecommendedMod(modName, Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.UnknownMod", modName), null);
        }

        public static RecommendedMod FromNoConnection(string modName)
        {
            return new RecommendedMod(modName, Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.NoConnectionMod", modName), null);
        }

        public static RecommendedMod FromWorkshop(ModDownloadItem downloadItem)
        {
            var displayName = $"{downloadItem.DisplayName} v{downloadItem.Version}";
            if (downloadItem.Banned)
            {
                displayName = Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.BannedMod", displayName);
            }

            return new RecommendedMod(downloadItem.ModName, displayName, GetWorkshopIcon(downloadItem.ModIconUrl), DownloadItem: downloadItem);
        }

        private static Asset<Texture2D>? GetWorkshopIcon(string? url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return null;
            }

            if (icon_cache.TryGetValue(url, out var icon))
            {
                return icon;
            }

            try
            {
                var bytes = icon_client.GetByteArrayAsync(url).GetAwaiter().GetResult();
                using (var ms = new MemoryStream(bytes))
                {
                    icon = Main.Assets.CreateUntracked<Texture2D>(ms, ".png");
                }
                return icon_cache[url] = icon;
            }
            catch
            {
                // ignore
                return null;
            }
        }
    }

    private sealed class RecommendedModItem : UIPanel
    {
        private RecommendedMod RecommendedMod
        {
            get;
            set
            {
                needsUpdating = true;
                field = value;
            }
        }

        private bool needsUpdating;
        private int modIconAdjust;

        public RecommendedModItem(RecommendedMod recommendedMod)
        {
            RecommendedMod = recommendedMod;

            BorderColor = new Color(89, 116, 213) * 0.7f;
            Height.Set(92f, 0f);
            Width.Set(0f, 1f);
            SetPadding(6f);

            UpdatePanelLook();
        }

        private void UpdatePanelLook()
        {
            needsUpdating = false;

            RemoveAllChildren();

            var visibilityToggle = VisibilityToggle.Recommended(RecommendedMod.InternalName);
            {
                visibilityToggle.HAlign = 1f;
                visibilityToggle.Top.Set(4f, 0f);
                visibilityToggle.Left.Set(-2f, 0f);
            }
            Append(visibilityToggle);

            var name = RecommendedMod.DisplayName;
            var modIconAsset = RecommendedMod.Icon ?? Mod.PlaceholderModIcon;

            modIconAdjust = 84;
            var modIcon = new UIImage(modIconAsset);
            {
                modIcon.Left.Set(0f, 0f);
                modIcon.Top.Set(0f, 0f);
                modIcon.Width.Set(80f, 0f);
                modIcon.Height.Set(80f, 0f);
                modIcon.ScaleToFit = true;
            }
            Append(modIcon);

            var modNameText = new UIText(name);
            {
                modNameText.Left.Set(modIconAdjust + 6f, 0f);
                modNameText.Top.Set(6f, 0f);
            }
            Append(modNameText);

            modIconAdjust = 85;

            // TODO: ModStateText

            RecalculateChildren();
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            var innerDims = GetInnerDimensions();
            var dividerPos = new Vector2(innerDims.X + 5f + modIconAdjust, _innerDimensions.Y + 30f);
            {
                spriteBatch.Draw(UICommon.DividerTexture.Value, dividerPos, null, Color.White, 0f, Vector2.Zero, new Vector2((_innerDimensions.Width - 10f - modIconAdjust) / 8f, 1f), SpriteEffects.None, 0f);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (needsUpdating)
            {
                UpdatePanelLook();
            }
        }
    }

    public UIState? PreviousUIState { get; set; }

    private CancellationTokenSource? cts;
    private Dictionary<string, RecommendedMod> mods = [];
    private Task<Dictionary<string, RecommendedMod>>? resolveModsTask;
    private UIElement? modPanel;
    private UIList? modList;
    private UILoaderAnimatedImage? uiLoader;
    private bool loading;
    private bool needToRemoveLoading;

    private UIAutoScaleTextTextPanel<LocalizedText>? reloadModsButton;
    private UIAutoScaleTextTextPanel<LocalizedText>? cancelOrSkipButton;
    private UIAutoScaleTextTextPanel<LocalizedText>? enableAllButton;
    private UIAutoScaleTextTextPanel<LocalizedText>? downloadAllButton;
    private UIAutoScaleTextTextPanel<LocalizedText>? ignoreAllButton;
    private UIAutoScaleTextTextPanel<LocalizedText>? refreshListButton;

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
            panel.Height = StyleDimension.FromPixelsAndPercent(-110, 1f);
            panel.BackgroundColor = UICommon.MainPanelBackground;
        }
        area.Append(panel);

        // Header and informative message
        var header = new UITextPanel<LocalizedText>(Language.GetText("Mods.PackBuilder.UI.RecommendsMods.UIHeader"), textScale: 0.8f, large: true);
        {
            header.HAlign = 0.5f;
            header.Top = StyleDimension.FromPixels(-35f);
            header.BackgroundColor = UICommon.DefaultUIBlue;
            header.WithPadding(15f);
        }
        area.Append(header);

        // I think the explanation only needs to be given when suddenly
        // prompted for now, not when presenting a single mod on purpose.
        var messagePanelHeight = 0f;
        if (!shownVoluntarily)
        {
            messagePanelHeight = 80f;

            var messagePanel = new UIPanel();
            {
                messagePanel.Width = StyleDimension.Fill;
                messagePanel.Height = StyleDimension.FromPixels(messagePanelHeight);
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
        }

        uiLoader = new UILoaderAnimatedImage(0.5f, 0.5f, 1f);

        // Real list
        var modScrollbar = new UIScrollbar();
        {
            modScrollbar.Height = StyleDimension.FromPixelsAndPercent(-(messagePanelHeight + 6f * 3f), 1f);
            modScrollbar.Top = StyleDimension.FromPixels(messagePanelHeight + 6f * 2f);
            modScrollbar.HAlign = 1f;
            modScrollbar.WithView(100f, 1000f);
        }
        panel.Append(modScrollbar);

        modPanel = new UIElement();
        {
            modPanel.Top = StyleDimension.FromPixels(messagePanelHeight + 6f);
            modPanel.Width = StyleDimension.FromPixelsAndPercent(-24f, 1f);
            modPanel.Height = StyleDimension.FromPixelsAndPercent(-modPanel.Top.Pixels, 1f);
            modPanel.SetPadding(6);
        }
        panel.Append(modPanel);

        modList = new UIList();
        {
            modList.Width = StyleDimension.Fill;
            modList.Height = StyleDimension.Fill;
            modList.ListPadding = 4f;
            modList.ManualSortMethod = _ => { };
        }
        modPanel.Append(modList);
        modList.SetScrollbar(modScrollbar);

        // Bottom buttons
        {
            var cancelOrSkipKey = shownVoluntarily ? "UI.Back" : "Mods.PackBuilder.UI.RecommendsMods.SkipButton";
            var cancelOrSkipTip = shownVoluntarily ? "Back" : "Skip";
            var buttons = new UIAutoScaleTextTextPanel<LocalizedText>[]
            {
                reloadModsButton = MakeButton("ReloadMods", "tModLoader.ModsReloadMods"), enableAllButton = MakeButton("EnableAll", "tModLoader.ModsEnableAll"), ignoreAllButton = MakeButton("IgnoreAll", "Mods.PackBuilder.UI.RecommendsMods.IgnoreAllButton"),
                cancelOrSkipButton = MakeButton(cancelOrSkipTip, cancelOrSkipKey), downloadAllButton = MakeButton("DownloadAll", "tModLoader.MBDownloadAll"), refreshListButton = MakeButton("RefreshList", "Mods.PackBuilder.UI.RecommendsMods.RefreshListButton"),
            };

            reloadModsButton.OnLeftClick += ButtonReloadMods;
            cancelOrSkipButton.OnLeftClick += ButtonCancelOrSkip;
            enableAllButton.OnLeftClick += ButtonEnableAll;
            downloadAllButton.OnLeftClick += ButtonDownloadAll;
            ignoreAllButton.OnLeftClick += ButtonIgnoreAll;
            refreshListButton.OnLeftClick += ButtonRefreshList;

            var widthFactor = 1f / 3f;
            var haligns = new[] { 0f, 0.5f, 1f };
            var tops = new[] { -65f, -20f };

            for (var i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                {
                    button.Width = StyleDimension.FromPixelsAndPercent(-10f, widthFactor);
                    button.Height = StyleDimension.FromPixels(40f);
                    button.VAlign = 1f;
                    button.HAlign = haligns[i % haligns.Length];
                    button.Top = StyleDimension.FromPixels(tops[i / (buttons.Length / tops.Length)]);
                    button.WithFadedMouseOver();
                }
                area.Append(button);
            }
        }

        Append(area);

        // PopulateList(modList);

        return;

        static UIAutoScaleTextTextPanel<LocalizedText> MakeButton(string tooltipPart, string fullKey, Color? textColor = null)
        {
            var button = new UIAutoScaleTextTextPanel<LocalizedText>(Language.GetText(fullKey));
            {
                if (textColor.HasValue)
                {
                    button.TextColor = textColor.Value;
                }

                var key = $"Mods.PackBuilder.UI.RecommendsMods.{tooltipPart}Tip";
                if (Language.Exists(key))
                {
                    button.OnDraw += e =>
                    {
                        if (e.IsMouseHovering)
                        {
                            UICommon.TooltipMouseText(Language.GetTextValue(key));
                        }
                    };
                }
            }
            return button;
        }
    }

    private void ButtonReloadMods(UIMouseEvent evt, UIElement listeningElement)
    {
        // TODO
    }

    private void ButtonCancelOrSkip(UIMouseEvent evt, UIElement listeningElement)
    {
        HandleBackButtonUsage();
    }

    private void ButtonEnableAll(UIMouseEvent evt, UIElement listeningElement)
    {
        // TODO
    }

    private void ButtonDownloadAll(UIMouseEvent evt, UIElement listeningElement)
    {
        // TODO
    }

    private void ButtonIgnoreAll(UIMouseEvent evt, UIElement listeningElement)
    {
        foreach (var (_, mods) in recommendations)
        {
            foreach (var mod in mods)
            {
                IgnoredRecommendations.SetIgnoredRecommendation(mod, true);
            }
        }
    }

    private void ButtonRefreshList(UIMouseEvent evt, UIElement listeningElement)
    {
        DeferPopulate();
    }

    public override void OnActivate()
    {
        base.OnActivate();

        cts = new CancellationTokenSource();

        DeferPopulate();
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();

        cts?.Cancel(throwOnFirstException: false);
        cts?.Dispose();
        cts = null;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        var updateNeeded = false;
        if (resolveModsTask is { IsCompleted: true })
        {
            mods = resolveModsTask.Result;

            updateNeeded = true;
            needToRemoveLoading = true;
            loading = false;
            resolveModsTask = null;
        }

        if (needToRemoveLoading && uiLoader is not null)
        {
            needToRemoveLoading = false;
            modPanel?.RemoveChild(uiLoader);
        }

        if (updateNeeded && modList is not null)
        {
            PopulateList(modList);
        }
    }

    private void PopulateList(UIList list)
    {
        list.Clear();

        foreach (var (mod, recommendedMods) in recommendations)
        {
            list.Add(new ModHeader(mod));

            foreach (var recommendation in recommendedMods)
            {
                if (mods.TryGetValue(recommendation, out var resolvedMod))
                {
                    list.Add(new RecommendedModItem(resolvedMod));
                }
                else
                {
                    list.Add(new RecommendedModItem(RecommendedMod.FromUnknown(recommendation)));
                }
            }
        }
    }

    private void DeferPopulate()
    {
        if (resolveModsTask is not null)
        {
            return;
        }

        loading = true;

        modList?.Clear();

        if (uiLoader is not null)
        {
            modPanel?.Append(uiLoader);
        }

        Recalculate();

        resolveModsTask = Task.Run(() => {
            var resolvedMods = new Dictionary<string, RecommendedMod>();

            var localMods = ModOrganizer.FindMods(logDuplicates: false);
            foreach (var localMod in localMods)
            {
                resolvedMods[localMod.Name] = RecommendedMod.FromLocalMod(localMod);
            }

            var workshopCandidates = recommendations.SelectMany(x => x.Recommendations).Distinct().Except(resolvedMods.Keys);
            foreach (var workshopMod in workshopCandidates)
            {
                if (LoadFromWorkshop(workshopMod) is { } workshopEntry)
                {
                    resolvedMods[workshopMod] = workshopEntry;
                }
            }

            return resolvedMods;
        }, cts?.Token ?? CancellationToken.None);

        return;

        static RecommendedMod? LoadFromWorkshop(string modName)
        {
            if (!SteamedWraps.SteamAvailable)
            {
                return RecommendedMod.FromNoConnection(modName);
            }

            var state = WorkshopHelper.QueryHelper.AQueryInstance.TryGetModDownloadItem(modName, out var item);

            if (!SteamedWraps.SteamAvailable)
            {
                return RecommendedMod.FromNoConnection(modName);
            }

            if (state != WorkshopHelper.WorkshopSearchReturnState.Success || item is null)
            {
                return null;
            }

            return RecommendedMod.FromWorkshop(item);
        }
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
