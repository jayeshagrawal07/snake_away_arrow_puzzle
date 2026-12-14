using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Standalone minimalist Help Center and About the Game modal sheet for Snake Puzzle.
/// Provides a searchable list of Help/FAQ topics and soft-card rich formatted detail views.
/// </summary>
public sealed class HelpAboutModalController : MonoBehaviour
{
    private struct ArticleSection
    {
        public string heading;
        public string body;
        public Color dotColor;
    }

    private struct HelpArticle
    {
        public string id;
        public string title;
        public ArticleSection[] sections;
        public string searchIndexText;
    }

    private sealed class ListRowRef
    {
        public HelpArticle article;
        public GameObject rowObj;
        public GameObject dividerObj;
    }

    private static readonly Color BackdropColor = new Color(0.059f, 0.090f, 0.165f, 0.56f);
    private static readonly Color SheetBgColor = Color.white;
    private static readonly Color TextDarkColor = new Color(0.059f, 0.090f, 0.165f);       // #0F172A
    private static readonly Color TextRowColor = new Color(0.118f, 0.161f, 0.231f);        // #1E293B
    private static readonly Color TextBodyColor = new Color(0.200f, 0.255f, 0.333f);       // #334155
    private static readonly Color TextMutedColor = new Color(0.392f, 0.455f, 0.545f);      // #64748B
    private static readonly Color TextChevronColor = new Color(0.580f, 0.639f, 0.722f);    // #94A3B8
    private static readonly Color DividerColor = new Color(0.933f, 0.949f, 0.965f, 1f);    // #EEF2F6
    private static readonly Color LightCircleBgColor = new Color(0.945f, 0.961f, 0.976f);  // #F1F5F9
    private static readonly Color CardSurfaceBgColor = new Color(0.973f, 0.980f, 0.988f);  // #F8FAFC
    private static readonly Color CardOutlineColor = new Color(0.886f, 0.910f, 0.941f);    // #E2E8F0

    private static readonly Color DotBlue = new Color(0.145f, 0.388f, 0.922f);
    private static readonly Color DotEmerald = new Color(0.063f, 0.725f, 0.506f);
    private static readonly Color DotCyan = new Color(0.055f, 0.647f, 0.914f);
    private static readonly Color DotAmber = new Color(0.961f, 0.620f, 0.043f);
    private static readonly Color DotViolet = new Color(0.545f, 0.361f, 0.965f);

    private GameObject modalRootObj;
    private RectTransform sheetRect;
    private RectTransform listViewportContainerRect;
    private RectTransform detailViewportContainerRect;
    private RectTransform bottomSearchDockRect;

    private ScrollRect listScrollRect;
    private RectTransform listContentRect;
    private ScrollRect detailScrollRect;
    private RectTransform detailContentRect;

    private TextMeshProUGUI headerTitleText;
    private Image headerLeftGlyphImage;
    private TMP_InputField searchInputField;
    private GameObject searchClearBtnObj;
    private GameObject emptySearchObj;
    private GameObject faqHeaderObj;

    private Sprite topRoundedSheetSprite;
    private Sprite circleSprite;
    private Sprite pillSprite;
    private Sprite tipCardSprite;
    private Sprite closeGlyphSprite;
    private Sprite backGlyphSprite;
    private Sprite forwardChevronSprite;

    private Sprite searchGlyphSprite;

    private TMP_FontAsset uiFont;
    private Action onHapticTap;
    private Action onModalClosed;

    private HelpArticle aboutGameArticle;
    private readonly List<HelpArticle> faqArticles = new List<HelpArticle>();
    private readonly List<ListRowRef> listRows = new List<ListRowRef>();
    private readonly List<GameObject> activeDetailBlocks = new List<GameObject>();

    private bool isBuilt;
    private bool isDetailOpen;
    private bool openedDirectlyToDetail;
    private int lastScreenWidth = -1;
    private int lastScreenHeight = -1;
    private Rect lastSafeArea;

    public bool IsOpen => modalRootObj != null && modalRootObj.activeSelf;
    public event Action<string> OnArticleOpened;

    public void Initialize(
        Transform canvasTransform,
        TMP_FontAsset defaultFont,
        Action hapticCallback,
        Action closedCallback)
    {
        uiFont = defaultFont != null ? defaultFont : TMP_Settings.defaultFontAsset;
        onHapticTap = hapticCallback;
        onModalClosed = closedCallback;

        if (!isBuilt)
        {
            BuildSprites();
            BuildArticles();
            BuildModalHierarchy(canvasTransform);
            isBuilt = true;
        }
    }

    public void OpenHelpList()
    {
        if (!isBuilt) return;

        openedDirectlyToDetail = false;
        isDetailOpen = false;
        UpdateSafeAreaLayout(true);

        if (searchInputField != null)
            searchInputField.SetTextWithoutNotify(string.Empty);
        if (searchClearBtnObj != null)
            searchClearBtnObj.SetActive(false);

        ApplySearchFilter(string.Empty);
        ShowListView();

        modalRootObj.SetActive(true);
        modalRootObj.transform.SetAsLastSibling();
    }

    public void OpenAboutDirect()
    {
        if (!isBuilt) return;

        openedDirectlyToDetail = true;
        UpdateSafeAreaLayout(true);
        OpenArticleDetail(aboutGameArticle);
        modalRootObj.SetActive(true);
        modalRootObj.transform.SetAsLastSibling();
    }

    public void CloseModal(bool invokeCallback = true)
    {
        if (modalRootObj == null || !modalRootObj.activeSelf)
            return;

        modalRootObj.SetActive(false);
        isDetailOpen = false;
        openedDirectlyToDetail = false;
        if (invokeCallback)
            onModalClosed?.Invoke();
    }

    private void LateUpdate()
    {
        if (!IsOpen) return;
        UpdateSafeAreaLayout(false);
    }

    private void BuildSprites()
    {
        topRoundedSheetSprite = CreateTopRoundedSheetSprite(512, 112f);
        circleSprite = CreateCrispCircleSprite(256);
        pillSprite = CreateCrispPillSprite(512, 248f);
        tipCardSprite = CreateCrispRoundedRectSprite(512, 56f);
        closeGlyphSprite = CreateCloseGlyphSprite(128);
        backGlyphSprite = CreateBackChevronSprite(128);
        forwardChevronSprite = CreateForwardChevronSprite(128);
        searchGlyphSprite = CreateSearchMagnifierSprite(128);
    }

    private void BuildArticles()
    {
        aboutGameArticle = CreateArticle(
            "about_snake_puzzle",
            "What is Snake Puzzle?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Minimalist Brain-Teaser",
                    dotColor = DotBlue,
                    body = "<b>Snake Puzzle</b> is a clean logic maze game where tightly interlocked snakes form handcrafted and algorithmic geometric boards. Every snake faces one direction and waits for a clear exit lane."
                },
                new ArticleSection
                {
                    heading = "Multiple Ways to Play",
                    dotColor = DotEmerald,
                    body = "Progress through handcrafted and procedural <b>Main Campaign</b> levels, or test your speed and accuracy in <b>Daily Challenge</b>, <b>1-Minute Rush</b>, and <b>Zero Hearts</b>."
                },
                new ArticleSection
                {
                    heading = "App Information",
                    dotColor = DotCyan,
                    body = "<b>Version 1.0</b>. All campaign levels, coin balances, boosters, and challenge snapshots are saved securely on your device."
                }
            });

        faqArticles.Clear();

        RegisterFaq(
            "faq_how_to_play",
            "How do I play?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Your Goal",
                    dotColor = DotBlue,
                    body = "<b>Clear the board</b> by helping every snake slither safely off the grid without colliding into another snake."
                },
                new ArticleSection
                {
                    heading = "Find a Free Path",
                    dotColor = DotEmerald,
                    body = "A snake <b>moves only when the path directly ahead of its head is clear</b> with zero blockers along its exit ray. Scan outer edges first to spot safe openings."
                },
                new ArticleSection
                {
                    heading = "Tap in the Right Order",
                    dotColor = DotCyan,
                    body = "<b>Tap snakes one by one</b> to free up lanes and unlock trapped snakes behind them. Choosing the right unwinding order solves even the tightest knot."
                },
                new ArticleSection
                {
                    heading = "Lives & Mistakes",
                    dotColor = DotAmber,
                    body = "Tapping a <b>blocked snake costs 1 heart</b> and gently bumps it back. Stay sharp—especially on timed levels and in <b>Zero Hearts</b> mode."
                },
                new ArticleSection
                {
                    heading = "Use Boosters",
                    dotColor = DotViolet,
                    body = "Need a hand on a dense board? Use <b>Hint</b> to spotlight a guaranteed free snake, <b>Clean</b> to remove any blocker, or <b>Grid</b> to reveal exact alignment lines."
                }
            });

        RegisterFaq(
            "faq_hint",
            "How do I get a Hint?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Highlight a Guaranteed Exit",
                    dotColor = DotAmber,
                    body = "Tap the circular <b>Hint</b> button at the bottom-left of the gameplay screen to instantly highlight a snake whose forward path is <b>100% clear right now</b>."
                },
                new ArticleSection
                {
                    heading = "How to Tap the Highlighted Snake",
                    dotColor = DotEmerald,
                    body = "Once a snake turns gold, <b>tap it to send it off the board safely</b> without risking any heart. Hints remain saved across levels until used."
                },
                new ArticleSection
                {
                    heading = "Getting More Hints",
                    dotColor = DotBlue,
                    body = "When your Hint counter shows <b>+</b>, tap it to open quick refill options—unlock <b>3 Hints for 500 Coins</b> or earn free Hints via an optional <b>Reward Ad</b>."
                }
            });

        RegisterFaq(
            "faq_clean",
            "What is the Clean (Eraser) booster?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Clear Any Blocker Instantly",
                    dotColor = DotViolet,
                    body = "The <b>Clean (Eraser)</b> booster in the bottom-center removes <b>any single snake you tap</b> immediately—even when its head is blocked by multiple other snakes."
                },
                new ArticleSection
                {
                    heading = "Best Strategy on Hard Knots",
                    dotColor = DotEmerald,
                    body = "Look for a long key snake blocking several exit rays at once. Clearing that one blocker often opens <b>three or more free moves</b> right behind it."
                },
                new ArticleSection
                {
                    heading = "Refilling Clean Uses",
                    dotColor = DotBlue,
                    body = "When your Clean stock runs empty, tap the Clean button anytime to pick up extra uses with <b>Coins</b> or a quick <b>Reward Ad</b>."
                }
            });

        RegisterFaq(
            "faq_grid",
            "What is the Grid booster?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Full Board Sightline Overlay",
                    dotColor = DotCyan,
                    body = "Activating the <b>Grid</b> booster at the bottom-right draws crisp coordinate lines across every active cell so you can trace straight exit paths without guessing."
                },
                new ArticleSection
                {
                    heading = "Toggle On & Off Anytime",
                    dotColor = DotBlue,
                    body = "After activating <b>Grid</b> on a level, tap the same button again anytime during that puzzle to hide or show the grid lines freely at zero extra cost."
                },
                new ArticleSection
                {
                    heading = "Ideal for Large Boards",
                    dotColor = DotEmerald,
                    body = "On wide multi-snake puzzles like <b>Daily Challenge</b> and later Campaign levels, Grid helps verify distant gaps before tapping."
                }
            });

        RegisterFaq(
            "faq_zoom_pan",
            "How do I zoom in and move the board?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Pinch to Zoom In & Out",
                    dotColor = DotBlue,
                    body = "Place <b>two fingers on the board and pinch outward</b> to zoom smoothly into crowded clusters, or pinch inward to inspect the full silhouette."
                },
                new ArticleSection
                {
                    heading = "Smooth Drag Panning",
                    dotColor = DotEmerald,
                    body = "While zoomed in, <b>drag smoothly across the board</b> to inspect corners and long spines cleanly without triggering accidental snake taps."
                },
                new ArticleSection
                {
                    heading = "One-Tap Reset Zoom",
                    dotColor = DotCyan,
                    body = "Whenever you are zoomed in, a handy <b>Reset Zoom</b> pill appears above the booster bar—tap it to snap the full puzzle back into view."
                }
            });

        RegisterFaq(
            "faq_challenges",
            "What are Challenge Modes & Daily Challenge?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Daily Challenge",
                    dotColor = DotViolet,
                    body = "A special large daily labyrinth. Your <b>first Daily Challenge run each day is free</b>, and you can replay anytime for brand-new puzzles via <b>500 Coins</b> or a <b>Reward Ad</b>."
                },
                new ArticleSection
                {
                    heading = "1-Minute Rush & Zero Hearts",
                    dotColor = DotBlue,
                    body = "<b>1-Minute Rush</b> challenges you to clear roughly 40 to 45 interlocked snakes in 60 seconds. <b>Zero Hearts</b> removes all spare lives—one wrong tap ends the run."
                },
                new ArticleSection
                {
                    heading = "Continue vs. New Game",
                    dotColor = DotEmerald,
                    body = "Incomplete runs are saved automatically. Tap <b>CONTINUE</b> to resume your exact saved board for free, or tap <b>NEW GAME</b> to start a brand-new unique board using <b>500 Coins</b> or a <b>Reward Ad</b>."
                }
            });

        RegisterFaq(
            "faq_lives_timer",
            "How do Lives & the Timer work?",
            new[]
            {
                new ArticleSection
                {
                    heading = "3 Hearts on Standard Levels",
                    dotColor = DotAmber,
                    body = "Main Campaign levels start with <b>3 Hearts</b> shown at the top-right beside your progress bar. Tapping a blocked snake costs <b>1 Heart</b>."
                },
                new ArticleSection
                {
                    heading = "Out of Hearts Options",
                    dotColor = DotViolet,
                    body = "If you lose all hearts before finishing, you can <b>Continue</b> from where you left off via Coins/Reward Ad or restart cleanly from the beginning."
                },
                new ArticleSection
                {
                    heading = "Countdown Timer (Level 11+)",
                    dotColor = DotBlue,
                    body = "Levels 1 through 10 have <b>no countdown timer</b>. Starting on <b>Level 11 and above</b>, a compact <b>02:30 timer</b> appears below the level title—clear the board before time runs out."
                }
            });

        RegisterFaq(
            "faq_coins_rewards",
            "How do Coins & Daily Rewards work?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Earning Coins in Gameplay",
                    dotColor = DotAmber,
                    body = "Earn <b>Coins</b> every time you clear a Main Campaign level (with bonus coins for remaining hearts) or complete <b>Daily Challenge</b>, <b>1-Minute Rush</b>, and <b>Zero Hearts</b>."
                },
                new ArticleSection
                {
                    heading = "Daily Rewards Calendar & 7-Day Streak",
                    dotColor = DotEmerald,
                    body = "Visit the <b>Daily</b> tab once a day to collect your calendar gift. Checking in consistently builds a <b>7-Day Streak</b> for a big milestone coin bonus."
                },
                new ArticleSection
                {
                    heading = "Spending Coins",
                    dotColor = DotBlue,
                    body = "Spend Coins on <b>Hint</b>, <b>Clean</b>, and <b>Grid</b> refills during tough puzzles, or to unlock additional <b>Challenge Mode</b> runs anytime."
                }
            });

        RegisterFaq(
            "faq_reset_progress",
            "How do I reset my game progress?",
            new[]
            {
                new ArticleSection
                {
                    heading = "Restart Current Level (Free)",
                    dotColor = DotBlue,
                    body = "To reset only the puzzle you are currently playing from move zero, open the <b>Pause</b> menu and tap <b>Restart Game</b>, or tap <b>Restart Game</b> on the Home screen."
                },
                new ArticleSection
                {
                    heading = "Keep Challenge Progress Safe",
                    dotColor = DotEmerald,
                    body = "Restarting a single puzzle inside gameplay never deletes your Coins, Boosters, Daily Streak, or other saved Campaign progress."
                },
                new ArticleSection
                {
                    heading = "Full Device Progress Reset",
                    dotColor = DotCyan,
                    body = "To erase all saved data and start from Level 1 with zero Coins, clear app storage in Android <b>Settings &gt; Apps &gt; Snake Puzzle &gt; Clear Data</b> or reinstall the game."
                }
            });
    }

    private HelpArticle CreateArticle(string id, string title, ArticleSection[] sections)
    {
        StringBuilder indexBuilder = new StringBuilder(title.Length + 384);
        indexBuilder.Append(title).Append(' ');
        if (sections != null)
        {
            for (int i = 0; i < sections.Length; i++)
            {
                indexBuilder.Append(sections[i].heading).Append(' ');
                indexBuilder.Append(sections[i].body.Replace("<b>", string.Empty).Replace("</b>", string.Empty)).Append(' ');
            }
        }

        return new HelpArticle
        {
            id = id,
            title = title,
            sections = sections,
            searchIndexText = indexBuilder.ToString().ToLowerInvariant()
        };
    }

    private void RegisterFaq(string id, string title, ArticleSection[] sections)
    {
        faqArticles.Add(CreateArticle(id, title, sections));
    }

    private void BuildModalHierarchy(Transform canvasTransform)
    {
        Transform existing = canvasTransform.Find("HelpAboutModal");
        if (existing != null) Destroy(existing.gameObject);

        modalRootObj = new GameObject("HelpAboutModal", typeof(RectTransform), typeof(Image), typeof(Button));
        modalRootObj.transform.SetParent(canvasTransform, false);
        Image backdropImg = modalRootObj.GetComponent<Image>();
        backdropImg.color = BackdropColor;
        backdropImg.raycastTarget = true;
        Button backdropBtn = modalRootObj.GetComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(() =>
        {
            onHapticTap?.Invoke();
            CloseModal(true);
        });

        RectTransform rootRt = modalRootObj.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Top-rounded full-height white bottom-sheet card
        GameObject sheetObj = new GameObject("HelpSheet", typeof(RectTransform), typeof(Image), typeof(Shadow));
        sheetObj.transform.SetParent(modalRootObj.transform, false);
        Image sheetImg = sheetObj.GetComponent<Image>();
        sheetImg.sprite = topRoundedSheetSprite;
        sheetImg.type = Image.Type.Sliced;
        sheetImg.color = SheetBgColor;
        sheetImg.pixelsPerUnitMultiplier = 1.0f;
        sheetImg.raycastTarget = true;

        Shadow sheetShadow = sheetObj.GetComponent<Shadow>();
        sheetShadow.effectColor = new Color(0.03f, 0.08f, 0.18f, 0.24f);
        sheetShadow.effectDistance = new Vector2(0f, 12f);

        sheetRect = sheetObj.GetComponent<RectTransform>();
        sheetRect.anchorMin = Vector2.zero;
        sheetRect.anchorMax = Vector2.one;
        sheetRect.offsetMin = Vector2.zero;
        sheetRect.offsetMax = new Vector2(0f, -64f);

        BuildHeaderBar(sheetObj.transform);
        BuildListView(sheetObj.transform);
        BuildDetailView(sheetObj.transform);
        BuildBottomSearchDock(sheetObj.transform);

        UpdateSafeAreaLayout(true);
        modalRootObj.SetActive(false);
    }

    private void BuildHeaderBar(Transform sheetTransform)
    {
        GameObject headerObj = new GameObject("HeaderBar", typeof(RectTransform));
        headerObj.transform.SetParent(sheetTransform, false);
        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 134f);

        GameObject leftBtnObj = new GameObject("HeaderLeftButton", typeof(RectTransform), typeof(Button), typeof(Image));
        leftBtnObj.transform.SetParent(headerObj.transform, false);
        Image leftBtnBg = leftBtnObj.GetComponent<Image>();
        leftBtnBg.sprite = circleSprite;
        leftBtnBg.type = Image.Type.Simple;
        leftBtnBg.preserveAspect = true;
        leftBtnBg.color = LightCircleBgColor;

        RectTransform leftBtnRt = leftBtnObj.GetComponent<RectTransform>();
        leftBtnRt.anchorMin = new Vector2(0f, 0.5f);
        leftBtnRt.anchorMax = new Vector2(0f, 0.5f);
        leftBtnRt.pivot = new Vector2(0.5f, 0.5f);
        leftBtnRt.anchoredPosition = new Vector2(76f, 0f);
        leftBtnRt.sizeDelta = new Vector2(76f, 76f);

        GameObject glyphObj = new GameObject("LeftGlyph", typeof(RectTransform), typeof(Image));
        glyphObj.transform.SetParent(leftBtnObj.transform, false);
        headerLeftGlyphImage = glyphObj.GetComponent<Image>();
        headerLeftGlyphImage.sprite = closeGlyphSprite;
        headerLeftGlyphImage.color = TextDarkColor;
        headerLeftGlyphImage.preserveAspect = true;
        headerLeftGlyphImage.raycastTarget = false;
        RectTransform glyphRt = glyphObj.GetComponent<RectTransform>();
        glyphRt.anchorMin = new Vector2(0.5f, 0.5f);
        glyphRt.anchorMax = new Vector2(0.5f, 0.5f);
        glyphRt.sizeDelta = new Vector2(36f, 36f);

        leftBtnObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            onHapticTap?.Invoke();
            if (isDetailOpen && !openedDirectlyToDetail)
                ShowListView();
            else
                CloseModal(true);
        });

        GameObject titleObj = new GameObject("HeaderTitle", typeof(RectTransform));
        titleObj.transform.SetParent(headerObj.transform, false);
        headerTitleText = titleObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(headerTitleText, "Help", 44f, FontStyles.Bold, TextDarkColor, TextAlignmentOptions.Center, false);
        headerTitleText.enableAutoSizing = true;
        headerTitleText.fontSizeMin = 26f;
        headerTitleText.fontSizeMax = 44f;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(136f, 8f);
        titleRt.offsetMax = new Vector2(-136f, -8f);

        CreateDivider(headerObj.transform, "HeaderDivider", 0f);
    }

    private void BuildListView(Transform sheetTransform)
    {
        GameObject containerObj = new GameObject("HelpListContainer", typeof(RectTransform), typeof(RectMask2D));
        containerObj.transform.SetParent(sheetTransform, false);
        listViewportContainerRect = containerObj.GetComponent<RectTransform>();
        listViewportContainerRect.anchorMin = Vector2.zero;
        listViewportContainerRect.anchorMax = Vector2.one;
        listViewportContainerRect.offsetMin = new Vector2(0f, 172f);
        listViewportContainerRect.offsetMax = new Vector2(0f, -134f);

        listScrollRect = containerObj.AddComponent<ScrollRect>();
        listScrollRect.horizontal = false;
        listScrollRect.vertical = true;
        listScrollRect.movementType = ScrollRect.MovementType.Elastic;
        listScrollRect.elasticity = 0.08f;
        listScrollRect.scrollSensitivity = 36f;
        listScrollRect.viewport = listViewportContainerRect;

        GameObject contentObj = new GameObject(
            "ListContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(containerObj.transform, false);
        listContentRect = contentObj.GetComponent<RectTransform>();
        listContentRect.anchorMin = new Vector2(0f, 1f);
        listContentRect.anchorMax = new Vector2(1f, 1f);
        listContentRect.pivot = new Vector2(0.5f, 1f);
        listContentRect.anchoredPosition = Vector2.zero;
        listContentRect.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(44, 44, 24, 48);
        vlg.spacing = 0f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        listScrollRect.content = listContentRect;

        faqHeaderObj = CreateSectionLabel(listContentRect, "FAQ", 38f, TextDarkColor, 76f, 8f);

        listRows.Clear();
        for (int i = 0; i < faqArticles.Count; i++)
        {
            ListRowRef rowRef = CreateTopicRow(listContentRect, faqArticles[i]);
            listRows.Add(rowRef);
        }

        emptySearchObj = new GameObject("NoResultsText", typeof(RectTransform), typeof(LayoutElement));
        emptySearchObj.transform.SetParent(listContentRect, false);
        TextMeshProUGUI emptyTmp = emptySearchObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(
            emptyTmp,
            "No matching help topics found.",
            32f,
            FontStyles.Normal,
            TextMutedColor,
            TextAlignmentOptions.Center,
            true);
        LayoutElement emptyLe = emptySearchObj.GetComponent<LayoutElement>();
        emptyLe.minHeight = 160f;
        emptyLe.preferredHeight = 160f;
        emptySearchObj.SetActive(false);
    }

    private void BuildDetailView(Transform sheetTransform)
    {
        GameObject containerObj = new GameObject("HelpDetailContainer", typeof(RectTransform), typeof(RectMask2D));
        containerObj.transform.SetParent(sheetTransform, false);
        detailViewportContainerRect = containerObj.GetComponent<RectTransform>();
        detailViewportContainerRect.anchorMin = Vector2.zero;
        detailViewportContainerRect.anchorMax = Vector2.one;
        detailViewportContainerRect.offsetMin = new Vector2(0f, 32f);
        detailViewportContainerRect.offsetMax = new Vector2(0f, -134f);

        detailScrollRect = containerObj.AddComponent<ScrollRect>();
        detailScrollRect.horizontal = false;
        detailScrollRect.vertical = true;
        detailScrollRect.movementType = ScrollRect.MovementType.Elastic;
        detailScrollRect.elasticity = 0.08f;
        detailScrollRect.scrollSensitivity = 36f;
        detailScrollRect.viewport = detailViewportContainerRect;

        GameObject contentObj = new GameObject(
            "DetailContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(containerObj.transform, false);
        detailContentRect = contentObj.GetComponent<RectTransform>();
        detailContentRect.anchorMin = new Vector2(0f, 1f);
        detailContentRect.anchorMax = new Vector2(1f, 1f);
        detailContentRect.pivot = new Vector2(0.5f, 1f);
        detailContentRect.anchoredPosition = Vector2.zero;
        detailContentRect.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 32, 64);
        vlg.spacing = 26f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        detailScrollRect.content = detailContentRect;
        containerObj.SetActive(false);
    }

    private void BuildBottomSearchDock(Transform sheetTransform)
    {
        GameObject dockObj = new GameObject("BottomSearchDock", typeof(RectTransform), typeof(Image));
        dockObj.transform.SetParent(sheetTransform, false);
        Image dockBg = dockObj.GetComponent<Image>();
        dockBg.color = Color.white;
        dockBg.raycastTarget = true;

        bottomSearchDockRect = dockObj.GetComponent<RectTransform>();
        bottomSearchDockRect.anchorMin = new Vector2(0f, 0f);
        bottomSearchDockRect.anchorMax = new Vector2(1f, 0f);
        bottomSearchDockRect.pivot = new Vector2(0.5f, 0f);
        bottomSearchDockRect.anchoredPosition = Vector2.zero;
        bottomSearchDockRect.sizeDelta = new Vector2(0f, 172f);

        GameObject topRule = new GameObject("DockTopDivider", typeof(RectTransform), typeof(Image));
        topRule.transform.SetParent(dockObj.transform, false);
        Image topRuleImg = topRule.GetComponent<Image>();
        topRuleImg.color = DividerColor;
        topRuleImg.raycastTarget = false;
        RectTransform ruleRt = topRule.GetComponent<RectTransform>();
        ruleRt.anchorMin = new Vector2(0f, 1f);
        ruleRt.anchorMax = new Vector2(1f, 1f);
        ruleRt.pivot = new Vector2(0.5f, 1f);
        ruleRt.sizeDelta = new Vector2(0f, 2f);

        GameObject pillObj = new GameObject(
            "SearchInputPill", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow), typeof(TMP_InputField));
        pillObj.transform.SetParent(dockObj.transform, false);
        Image pillImg = pillObj.GetComponent<Image>();
        pillImg.sprite = pillSprite;
        pillImg.type = Image.Type.Sliced;
        pillImg.color = CardSurfaceBgColor;
        pillImg.pixelsPerUnitMultiplier = 256f / 100f;

        Outline pillOutline = pillObj.GetComponent<Outline>();
        pillOutline.effectColor = CardOutlineColor;
        pillOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow pillShadow = pillObj.GetComponent<Shadow>();
        pillShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        pillShadow.effectDistance = new Vector2(0f, -6f);

        RectTransform pillRt = pillObj.GetComponent<RectTransform>();
        pillRt.anchorMin = new Vector2(0f, 1f);
        pillRt.anchorMax = new Vector2(1f, 1f);
        pillRt.pivot = new Vector2(0.5f, 1f);
        pillRt.anchoredPosition = new Vector2(0f, -24f);
        pillRt.sizeDelta = new Vector2(-88f, 100f);

        GameObject searchIconObj = new GameObject("SearchIcon", typeof(RectTransform), typeof(Image));
        searchIconObj.transform.SetParent(pillObj.transform, false);
        Image searchIconImg = searchIconObj.GetComponent<Image>();
        searchIconImg.sprite = searchGlyphSprite;
        searchIconImg.color = TextChevronColor;
        searchIconImg.preserveAspect = true;
        searchIconImg.raycastTarget = false;
        RectTransform searchIconRt = searchIconObj.GetComponent<RectTransform>();
        searchIconRt.anchorMin = new Vector2(0f, 0.5f);
        searchIconRt.anchorMax = new Vector2(0f, 0.5f);
        searchIconRt.pivot = new Vector2(0.5f, 0.5f);
        searchIconRt.anchoredPosition = new Vector2(54f, 0f);
        searchIconRt.sizeDelta = new Vector2(38f, 38f);

        GameObject viewportObj = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        viewportObj.transform.SetParent(pillObj.transform, false);
        RectTransform viewportRt = viewportObj.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = new Vector2(98f, 8f);
        viewportRt.offsetMax = new Vector2(-90f, -8f);

        GameObject placeholderObj = new GameObject("Placeholder", typeof(RectTransform));
        placeholderObj.transform.SetParent(viewportObj.transform, false);
        TextMeshProUGUI placeholderTmp = placeholderObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(
            placeholderTmp, "Search", 32f, FontStyles.Normal, TextChevronColor, TextAlignmentOptions.MidlineLeft, false);
        RectTransform phRt = placeholderObj.GetComponent<RectTransform>();
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.offsetMin = Vector2.zero;
        phRt.offsetMax = Vector2.zero;

        GameObject textObj = new GameObject("InputText", typeof(RectTransform));
        textObj.transform.SetParent(viewportObj.transform, false);
        TextMeshProUGUI inputTmp = textObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(
            inputTmp, string.Empty, 32f, FontStyles.Normal, TextDarkColor, TextAlignmentOptions.MidlineLeft, false);
        inputTmp.richText = false;
        RectTransform txtRt = textObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        searchInputField = pillObj.GetComponent<TMP_InputField>();
        searchInputField.textViewport = viewportRt;
        searchInputField.textComponent = inputTmp;
        searchInputField.placeholder = placeholderTmp;
        searchInputField.fontAsset = uiFont;
        searchInputField.pointSize = 32f;
        searchInputField.contentType = TMP_InputField.ContentType.Standard;
        searchInputField.lineType = TMP_InputField.LineType.SingleLine;
        searchInputField.richText = false;

        GameObject clearObj = new GameObject("ClearSearchBtn", typeof(RectTransform), typeof(Button), typeof(Image));
        clearObj.transform.SetParent(pillObj.transform, false);
        Image clearBg = clearObj.GetComponent<Image>();
        clearBg.sprite = circleSprite;
        clearBg.type = Image.Type.Simple;
        clearBg.preserveAspect = true;
        clearBg.color = DividerColor;
        RectTransform clearRt = clearObj.GetComponent<RectTransform>();
        clearRt.anchorMin = new Vector2(1f, 0.5f);
        clearRt.anchorMax = new Vector2(1f, 0.5f);
        clearRt.pivot = new Vector2(0.5f, 0.5f);
        clearRt.anchoredPosition = new Vector2(-48f, 0f);
        clearRt.sizeDelta = new Vector2(48f, 48f);

        GameObject clearGlyphObj = new GameObject("ClearGlyph", typeof(RectTransform), typeof(Image));
        clearGlyphObj.transform.SetParent(clearObj.transform, false);
        Image clearGlyphImg = clearGlyphObj.GetComponent<Image>();
        clearGlyphImg.sprite = closeGlyphSprite;
        clearGlyphImg.color = TextMutedColor;
        clearGlyphImg.preserveAspect = true;
        clearGlyphImg.raycastTarget = false;
        RectTransform clearGlyphRt = clearGlyphObj.GetComponent<RectTransform>();
        clearGlyphRt.anchorMin = new Vector2(0.5f, 0.5f);
        clearGlyphRt.anchorMax = new Vector2(0.5f, 0.5f);
        clearGlyphRt.sizeDelta = new Vector2(20f, 20f);

        searchClearBtnObj = clearObj;
        clearObj.SetActive(false);

        clearObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            onHapticTap?.Invoke();
            searchInputField.text = string.Empty;
            searchInputField.ActivateInputField();
        });

        searchInputField.onValueChanged.AddListener(query =>
        {
            if (searchClearBtnObj != null)
                searchClearBtnObj.SetActive(!string.IsNullOrEmpty(query));
            ApplySearchFilter(query);
        });
    }

    private GameObject CreateSectionLabel(
        RectTransform parent,
        string text,
        float fontSize,
        Color color,
        float height,
        float topSpace)
    {
        GameObject wrapper = new GameObject($"Section_{text}", typeof(RectTransform), typeof(LayoutElement));
        wrapper.transform.SetParent(parent, false);
        LayoutElement le = wrapper.GetComponent<LayoutElement>();
        le.minHeight = height + topSpace;
        le.preferredHeight = height + topSpace;

        GameObject textObj = new GameObject("Label", typeof(RectTransform));
        textObj.transform.SetParent(wrapper.transform, false);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(tmp, text, fontSize, FontStyles.Bold, color, TextAlignmentOptions.BottomLeft, false);
        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 10f);
        rt.offsetMax = new Vector2(0f, -topSpace);

        return wrapper;
    }

    private ListRowRef CreateTopicRow(RectTransform parent, HelpArticle article)
    {
        GameObject rowObj = new GameObject(
            $"Row_{article.id}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        rowObj.transform.SetParent(parent, false);
        Image rowBg = rowObj.GetComponent<Image>();
        rowBg.color = Color.white;
        rowBg.raycastTarget = true;

        LayoutElement le = rowObj.GetComponent<LayoutElement>();
        le.minHeight = 124f;
        le.preferredHeight = 124f;

        GameObject titleObj = new GameObject("RowTitle", typeof(RectTransform));
        titleObj.transform.SetParent(rowObj.transform, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        ConfigureTmpText(titleTmp, article.title, 35f, FontStyles.Bold, TextRowColor, TextAlignmentOptions.MidlineLeft, true);
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = Vector2.zero;
        titleRt.anchorMax = Vector2.one;
        titleRt.offsetMin = new Vector2(4f, 10f);
        titleRt.offsetMax = new Vector2(-60f, -10f);

        GameObject chevObj = new GameObject("Chevron", typeof(RectTransform), typeof(Image));
        chevObj.transform.SetParent(rowObj.transform, false);
        Image chevImg = chevObj.GetComponent<Image>();
        chevImg.sprite = forwardChevronSprite;
        chevImg.color = TextChevronColor;
        chevImg.preserveAspect = true;
        chevImg.raycastTarget = false;
        RectTransform chevRt = chevObj.GetComponent<RectTransform>();
        chevRt.anchorMin = new Vector2(1f, 0.5f);
        chevRt.anchorMax = new Vector2(1f, 0.5f);
        chevRt.pivot = new Vector2(1f, 0.5f);
        chevRt.anchoredPosition = new Vector2(-6f, 0f);
        chevRt.sizeDelta = new Vector2(28f, 28f);

        GameObject divObj = new GameObject($"Div_{article.id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        divObj.transform.SetParent(parent, false);
        Image divImg = divObj.GetComponent<Image>();
        divImg.color = DividerColor;
        divImg.raycastTarget = false;
        LayoutElement divLe = divObj.GetComponent<LayoutElement>();
        divLe.minHeight = 2f;
        divLe.preferredHeight = 2f;

        HelpArticle captured = article;
        Button btn = rowObj.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = CardSurfaceBgColor;
        cb.pressedColor = LightCircleBgColor;
        cb.selectedColor = Color.white;
        btn.colors = cb;
        btn.onClick.AddListener(() =>
        {
            onHapticTap?.Invoke();
            OpenArticleDetail(captured);
        });

        return new ListRowRef
        {
            article = article,
            rowObj = rowObj,
            dividerObj = divObj
        };
    }

    private void ShowListView()
    {
        isDetailOpen = false;
        if (headerTitleText != null)
            headerTitleText.text = "Help";
        if (headerLeftGlyphImage != null)
            headerLeftGlyphImage.sprite = closeGlyphSprite;

        if (listViewportContainerRect != null)
            listViewportContainerRect.gameObject.SetActive(true);
        if (bottomSearchDockRect != null)
            bottomSearchDockRect.gameObject.SetActive(true);
        if (detailViewportContainerRect != null)
            detailViewportContainerRect.gameObject.SetActive(false);

        if (listContentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContentRect);
        if (listScrollRect != null)
            listScrollRect.verticalNormalizedPosition = 1f;
    }

    private void OpenArticleDetail(HelpArticle article)
    {
        isDetailOpen = true;
        if (headerTitleText != null)
            headerTitleText.text = article.title;
        if (headerLeftGlyphImage != null)
            headerLeftGlyphImage.sprite = backGlyphSprite;

        if (listViewportContainerRect != null)
            listViewportContainerRect.gameObject.SetActive(false);
        if (bottomSearchDockRect != null)
            bottomSearchDockRect.gameObject.SetActive(false);
        if (detailViewportContainerRect != null)
            detailViewportContainerRect.gameObject.SetActive(true);

        RebuildDetailContent(article);

        if (detailContentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(detailContentRect);
        if (detailScrollRect != null)
            detailScrollRect.verticalNormalizedPosition = 1f;

        OnArticleOpened?.Invoke(article.id);
    }

    private void RebuildDetailContent(HelpArticle article)
    {
        for (int i = 0; i < activeDetailBlocks.Count; i++)
        {
            if (activeDetailBlocks[i] != null)
                Destroy(activeDetailBlocks[i]);
        }
        activeDetailBlocks.Clear();

        if (detailContentRect == null || article.sections == null)
            return;

        for (int i = 0; i < article.sections.Length; i++)
        {
            ArticleSection section = article.sections[i];

            GameObject cardObj = new GameObject(
                $"TipCard_{i}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup));
            cardObj.transform.SetParent(detailContentRect, false);

            Image cardImg = cardObj.GetComponent<Image>();
            cardImg.sprite = tipCardSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = CardSurfaceBgColor;
            cardImg.pixelsPerUnitMultiplier = 1.15f;
            cardImg.raycastTarget = false;

            Outline cardOutline = cardObj.GetComponent<Outline>();
            cardOutline.effectColor = CardOutlineColor;
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

            VerticalLayoutGroup cardVlg = cardObj.GetComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(34, 34, 28, 32);
            cardVlg.spacing = 14f;
            cardVlg.childAlignment = TextAnchor.UpperLeft;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            GameObject headRowObj = new GameObject("HeadingRow", typeof(RectTransform), typeof(LayoutElement));
            headRowObj.transform.SetParent(cardObj.transform, false);
            LayoutElement headLe = headRowObj.GetComponent<LayoutElement>();
            headLe.minHeight = 56f;
            headLe.preferredHeight = 56f;

            GameObject dotObj = new GameObject("AccentDot", typeof(RectTransform), typeof(Image));
            dotObj.transform.SetParent(headRowObj.transform, false);
            Image dotImg = dotObj.GetComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = section.dotColor;
            dotImg.preserveAspect = true;
            dotImg.raycastTarget = false;
            RectTransform dotRt = dotObj.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.pivot = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(0f, 0f);
            dotRt.sizeDelta = new Vector2(18f, 18f);

            GameObject headTxtObj = new GameObject("HeadingText", typeof(RectTransform));
            headTxtObj.transform.SetParent(headRowObj.transform, false);
            TextMeshProUGUI headTmp = headTxtObj.AddComponent<TextMeshProUGUI>();
            ConfigureTmpText(
                headTmp, section.heading, 42f, FontStyles.Bold, TextDarkColor, TextAlignmentOptions.MidlineLeft, true);
            headTmp.enableAutoSizing = true;
            headTmp.fontSizeMin = 32f;
            headTmp.fontSizeMax = 42f;
            RectTransform headTxtRt = headTxtObj.GetComponent<RectTransform>();
            headTxtRt.anchorMin = Vector2.zero;
            headTxtRt.anchorMax = Vector2.one;
            headTxtRt.offsetMin = new Vector2(34f, 0f);
            headTxtRt.offsetMax = Vector2.zero;

            GameObject bodyObj = new GameObject("BodyParagraph", typeof(RectTransform));
            bodyObj.transform.SetParent(cardObj.transform, false);
            TextMeshProUGUI bodyTmp = bodyObj.AddComponent<TextMeshProUGUI>();
            ConfigureTmpText(
                bodyTmp, section.body, 32f, FontStyles.Normal, TextBodyColor, TextAlignmentOptions.TopLeft, true);
            bodyTmp.richText = true;
            bodyTmp.lineSpacing = 16f;

            activeDetailBlocks.Add(cardObj);
        }
    }

    private void ApplySearchFilter(string rawQuery)
    {
        string query = string.IsNullOrEmpty(rawQuery) ? string.Empty : rawQuery.Trim().ToLowerInvariant();
        bool hasQuery = query.Length > 0;

        int visibleCount = 0;
        ListRowRef lastVisibleRow = null;

        for (int i = 0; i < listRows.Count; i++)
        {
            ListRowRef row = listRows[i];
            bool match = !hasQuery || MatchesKeywords(row.article.searchIndexText, query);
            row.rowObj.SetActive(match);
            row.dividerObj.SetActive(match);
            if (!match) continue;

            visibleCount++;
            lastVisibleRow = row;
        }

        if (lastVisibleRow != null && lastVisibleRow.dividerObj != null)
            lastVisibleRow.dividerObj.SetActive(false);

        if (faqHeaderObj != null) faqHeaderObj.SetActive(visibleCount > 0);
        if (emptySearchObj != null) emptySearchObj.SetActive(visibleCount == 0);

        if (listContentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContentRect);
    }

    private static bool MatchesKeywords(string indexText, string query)
    {
        if (string.IsNullOrEmpty(query)) return true;
        if (indexText.Contains(query)) return true;

        string[] tokens = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length <= 1) return false;

        for (int i = 0; i < tokens.Length; i++)
        {
            if (!indexText.Contains(tokens[i]))
                return false;
        }
        return true;
    }

    private void UpdateSafeAreaLayout(bool force)
    {
        if (sheetRect == null || modalRootObj == null)
            return;

        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);

        if (!force
            && lastScreenWidth == Screen.width
            && lastScreenHeight == Screen.height
            && lastSafeArea == safe)
            return;

        Canvas rootCanvas = modalRootObj.GetComponentInParent<Canvas>();
        float scaleFactor = rootCanvas != null ? Mathf.Max(0.0001f, rootCanvas.scaleFactor) : 1f;

        float leftInset = safe.xMin / scaleFactor;
        float rightInset = (Screen.width - safe.xMax) / scaleFactor;
        float bottomInset = safe.yMin / scaleFactor;
        float topInset = (Screen.height - safe.yMax) / scaleFactor;

        float topSheetGap = Mathf.Max(48f, topInset + 36f);
        sheetRect.offsetMin = new Vector2(leftInset, 0f);
        sheetRect.offsetMax = new Vector2(-rightInset, -topSheetGap);

        float searchDockHeight = 160f + bottomInset + 24f;
        if (bottomSearchDockRect != null)
            bottomSearchDockRect.sizeDelta = new Vector2(0f, searchDockHeight);

        if (listViewportContainerRect != null)
            listViewportContainerRect.offsetMin = new Vector2(0f, searchDockHeight);

        if (detailViewportContainerRect != null)
            detailViewportContainerRect.offsetMin = new Vector2(0f, bottomInset + 24f);

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        lastSafeArea = safe;
    }

    private void ConfigureTmpText(
        TextMeshProUGUI tmp,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment,
        bool wrap)
    {
        if (uiFont != null)
            tmp.font = uiFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
        tmp.transform.localScale = Vector3.one;
    }

    private static void CreateDivider(Transform parent, string name, float yFromBottom)
    {
        GameObject divObj = new GameObject(name, typeof(RectTransform), typeof(Image));
        divObj.transform.SetParent(parent, false);
        Image divImg = divObj.GetComponent<Image>();
        divImg.color = DividerColor;
        divImg.raycastTarget = false;
        RectTransform rt = divObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, yFromBottom);
        rt.sizeDelta = new Vector2(0f, 2f);
    }

    private static void ConfigureTexture(Texture2D tex)
    {
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 1;
    }

    private static Sprite CreateTopRoundedSheetSprite(int size, float topRadius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - topRadius);
        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = y >= half ? (y - half) - boxHalf : -topRadius - 2f;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float alpha = Mathf.Clamp01(0.5f - (outDist + inDist - topRadius));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        float b = Mathf.Min(topRadius + 8f, (size - 4f) * 0.5f);
        return Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect,
            new Vector4(b, 8f, b, b));
    }

    private static Sprite CreateCrispRoundedRectSprite(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - radius);
        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float alpha = Mathf.Clamp01(0.5f - (outDist + inDist - radius));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        float b = Mathf.Min(radius + 8f, (size - 4f) * 0.5f);
        return Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect,
            new Vector4(b, b, b, b));
    }

    private static Sprite CreateCrispCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float radius = size * 0.46f;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float alpha = Mathf.Clamp01(0.5f + (radius - Vector2.Distance(new Vector2(x, y), center)));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCrispPillSprite(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, half - 3f - radius);

        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalfW;
                float py = Mathf.Abs(y - half);
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float alpha = Mathf.Clamp01(0.5f - (outDist - radius));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect,
            new Vector4(252f, 0f, 252f, 0f));
    }

    private static Sprite CreateCloseGlyphSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.088f;

        Vector2 a1 = new Vector2(-0.46f, -0.46f);
        Vector2 b1 = new Vector2(0.46f, 0.46f);
        Vector2 a2 = new Vector2(-0.46f, 0.46f);
        Vector2 b2 = new Vector2(0.46f, -0.46f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float dist = Mathf.Min(DistToSegment(p, a1, b1), DistToSegment(p, a2, b2));
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateBackChevronSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.095f;

        Vector2 tip = new Vector2(-0.56f, 0f);
        Vector2 tail = new Vector2(0.56f, 0f);
        Vector2 wingTop = new Vector2(-0.04f, 0.50f);
        Vector2 wingBot = new Vector2(-0.04f, -0.50f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float dist = Mathf.Min(
                    DistToSegment(p, tip, tail),
                    Mathf.Min(DistToSegment(p, tip, wingTop), DistToSegment(p, tip, wingBot)));
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateForwardChevronSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.095f;

        Vector2 top = new Vector2(-0.18f, 0.50f);
        Vector2 mid = new Vector2(0.30f, 0f);
        Vector2 bot = new Vector2(-0.18f, -0.50f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float dist = Mathf.Min(DistToSegment(p, top, mid), DistToSegment(p, mid, bot));
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateSearchMagnifierSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureTexture(tex);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.075f;

        Vector2 lensCenter = new Vector2(-0.14f, 0.14f);
        Vector2 handleStart = new Vector2(0.18f, -0.18f);
        Vector2 handleEnd = new Vector2(0.58f, -0.58f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float ringDist = Mathf.Abs(Vector2.Distance(p, lensCenter) - 0.42f);
                float handleDist = DistToSegment(p, handleStart, handleEnd);
                float dist = Mathf.Min(ringDist, handleDist);
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.00001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }
}
