using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// RHC-7 preparation shift:
/// each day four new bones arrive in the crate, the player cleans them,
/// identifies each bone in the illustrated atlas and files it in the collection.
/// The main run is 12 bones; the last two remain as an optional continuation.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public enum State
    {
        Closed,
        Opening,
        Inspecting,
        Taking,
        Cleaning,
        Identifying,
        Identified,
        Returning,
        DaySummary,
        Final
    }

    [Header("Scene")]
    public Camera cam;
    public Transform crateRoot;
    public Transform crateLid;
    public Transform prepPad;
    public Transform referenceBook;
    public Transform bookLid;
    public Transform finishedCrate;
    public Transform[] finishedSlots;
    public LevelDefinition level;
    public Light crateLight;
    public GameBone[] bones;
    public BoneCleaningV2 cleaning;
    public ToolShelfInteraction tools;
    public Transform activeBonesRoot;
    public Light workLight;

    [Header("Legacy scene data")]
    public SpeciesDefinition[] speciesDefinitions;
    public float cleanThreshold = 0.60f;

    [Header("Cameras")]
    public Vector3 crateViewPosition = new Vector3(2.05f, 2.25f, -0.62f);
    public Vector3 crateViewTarget = new Vector3(2.30f, 0.50f, 0.40f);
    public float crateViewFov = 50f;

    public Vector3 prepViewPosition = new Vector3(0f, 1.72f, -1.65f);
    public Vector3 prepViewTarget = new Vector3(0f, 1.02f, 0f);
    public float prepViewFov = 52f;
    public Vector3 finishedViewPosition = new Vector3(-1.55f, 2.30f, -0.42f);
    public Vector3 finishedViewTarget = new Vector3(-2.28f, 0.42f, 0.42f);
    public float finishedViewFov = 50f;

    [Header("Animation")]
    public float lidOpenAngle = 105f;
    public float openDuration = 0.55f;
    public float cameraDuration = 0.72f;
    public float flightDuration = 0.95f;

    [Header("Progress")]
    public int bonesPerDay = 4;
    public int mainBones = 12;
    public int totalBones = 14;
    [Range(0.30f, 0.95f)] public float recommendationThreshold = 0.60f;
    [Range(0.10f, 0.80f)] public float noteThreshold = 0.50f;
    [Tooltip("Display scale for the scanned bones on the table and in the collection.")]
    [Range(1f, 2.5f)] public float boneDisplayScale = 1.8f;

    [Header("HUD")]
    public bool showHud = true;

    [Header("Tutorial")]
    public bool tutorialEnabled = true;

    public GameBone CurrentBone { get { return current; } }
    public int SolvedCount { get { return solved; } }
    public int BoneCount { get { return totalBones; } }
    public bool Complete { get { return state == State.Final; } }
    public bool IsBookReady { get { return state == State.Identifying; } }
    public bool IsIdentifying { get { return state == State.Identifying; } }
    public bool IsFinishedView
    {
        get { return state == State.Identified || state == State.DaySummary || state == State.Final; }
    }
    public string CurrentHint { get { return current != null ? current.identificationHint : ""; } }
    public int CurrentDay { get { return currentDay; } }
    public int DaySolved { get { return daySolved; } }
    public int DaySize { get { return dayPlan.Count; } }
    public BonePage CurrentPage { get { return currentPage; } }

    State state = State.Closed;
    GameBone current;
    GameBone hovered;
    bool hoverCrate;
    int solved;
    int daySolved;
    int allWrongAttempts;
    int dayWrongAttempts;
    int currentDay = 1;
    float currentCleanliness;
    bool cleanAnnounced;
    float identifiedDwell;
    float messageTimer;
    string message = "";

    readonly List<BonePage> remaining = new List<BonePage>();
    readonly List<BonePage> dayPlan = new List<BonePage>();
    readonly List<GameBone> dayBones = new List<GameBone>();
    readonly List<GameObject> spawned = new List<GameObject>();
    readonly List<float> dayScores = new List<float>();
    readonly List<float> allScores = new List<float>();
    readonly List<string> dayResults = new List<string>();
    readonly Dictionary<string, Texture2D> atlasCache = new Dictionary<string, Texture2D>();
    BonePage currentPage;
    int pageIndex;

    float dayAverage;
    float allAverage;
    int dayNotes;
    int allNotes;
    bool summaryIsFinal;

    Quaternion lidClosed;
    float lidT;

    bool cameraMoving;
    float cameraT;
    float cameraTime;
    Vector3 camStartPos, camEndPos;
    Quaternion camStartRot, camEndRot;
    float camStartFov, camEndFov;

    bool boneMoving;
    float boneT;
    float boneTime;
    Vector3 boneStartPos, boneEndPos;
    Quaternion boneStartRot, boneEndRot;
    Vector3 boneStartScale, boneEndScale;
    float boneArc;
    float boneClearance;

    Quaternion bookClosed;
    float bookT;

    GUIStyle panelStyle, titleStyle, bodyStyle, smallStyle, buttonStyle, messageStyle;
    GUIStyle bookTitleStyle, bookBodyStyle, bookSmallStyle, bookButtonStyle, bookActionStyle;
    GUIStyle summaryTitleStyle, summaryBodyStyle, summarySmallStyle, summaryButtonStyle, summaryAccentStyle, summaryActionStyle;
    bool stylesReady;

    bool tutorialActive;
    bool tutorialComplete;
    bool tutorialHintRevealed;
    int tutorialStage;
    float tutorialStageTime;
    GUIStyle tutorialTitleStyle, tutorialBodyStyle, tutorialSmallStyle;
    GUIStyle tutorialButtonStyle, tutorialHintStyle, tutorialPulseStyle;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (cleaning == null) cleaning = Object.FindFirstObjectByType<BoneCleaningV2>();
        if (tools == null) tools = Object.FindFirstObjectByType<ToolShelfInteraction>();

        if (bones == null || bones.Length == 0)
            bones = Object.FindObjectsByType<GameBone>(FindObjectsSortMode.None);

        if (crateLid != null) lidClosed = crateLid.localRotation;
        if (bookLid != null) bookClosed = bookLid.localRotation;
        if (cleaning != null)
        {
            cleaning.enabled = false;
            cleaning.showHud = false;
            cleaning.SetWorkView(prepViewPosition,
                Quaternion.LookRotation((prepViewTarget - prepViewPosition).normalized));
        }
        if (tools != null) tools.enabled = false;
        if (crateLight != null) crateLight.enabled = false;
        if (finishedCrate == null)
        {
            var crate = GameObject.Find("FinishedCrate");
            if (crate != null) finishedCrate = crate.transform;
        }
        if (prepPad == null)
        {
            var pad = GameObject.Find("BonePadV2");
            if (pad != null) prepPad = pad.transform;
        }
        if (activeBonesRoot == null)
        {
            var root = GameObject.Find("ActiveBones");
            if (root == null)
            {
                root = new GameObject("ActiveBones");
                root.transform.SetParent(transform.parent, false);
            }
            activeBonesRoot = root.transform;
        }
        if (workLight == null)
        {
            var go = new GameObject("CleaningWorkLamp");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0.24f, 2.55f, 0.72f);
            workLight = go.AddComponent<Light>();
            workLight.type = LightType.Point;
            workLight.color = new Color(1f, 0.90f, 0.74f);
            workLight.range = 4.2f;
            workLight.intensity = 2.4f;
            workLight.shadows = LightShadows.Soft;
            workLight.shadowStrength = 0.55f;
        }
        if (workLight != null) workLight.enabled = false;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        SetCamera(crateViewPosition, crateViewTarget, crateViewFov);
        SetLid(0f);
        ResetShift();
        ShowMessage("ЩЁЛКНИТЕ ПО ЯЩИКУ, ЧТОБЫ ОТКРЫТЬ", 12f);
    }

    void ResetShift()
    {
        for (int i = 0; i < spawned.Count; i++)
            if (spawned[i] != null) Destroy(spawned[i]);
        spawned.Clear();
        dayBones.Clear();
        remaining.Clear();
        remaining.AddRange(BoneCatalog.PlayablePages());
        allScores.Clear();
        allWrongAttempts = 0;
        solved = 0;
        currentDay = 1;
        tutorialActive = false;
        tutorialComplete = false;
        tutorialHintRevealed = false;
        tutorialStage = 0;
        tutorialStageTime = 0f;
        StartDay();
    }

    void StartDay()
    {
        dayPlan.Clear();
        dayBones.Clear();
        dayScores.Clear();
        dayResults.Clear();
        daySolved = 0;
        dayWrongAttempts = 0;
        dayNotes = 0;
        dayAverage = 0f;
        summaryIsFinal = false;
        current = null;
        hovered = null;
        currentPage = null;
        pageIndex = 0;
        message = "";
        messageTimer = 0f;

        BuildDayPlan();
        SpawnDayBones();

        lidT = 0f;
        SetLid(0f);
        SetCamera(crateViewPosition, crateViewTarget, crateViewFov);
        state = State.Closed;
        if (crateLight != null) crateLight.enabled = false;
        if (workLight != null) workLight.enabled = false;
        ShowMessage("ДЕНЬ " + currentDay + " · В ЯЩИКЕ " + dayBones.Count + " КОСТИ", 3.2f);
    }

    void BuildDayPlan()
    {
        var trexPool = new List<BonePage>();
        var trikePool = new List<BonePage>();
        for (int i = 0; i < remaining.Count; i++)
        {
            if (remaining[i].chapter == BoneChapter.Trex) trexPool.Add(remaining[i]);
            else trikePool.Add(remaining[i]);
        }

        int trexWanted, trikeWanted;
        if (currentDay <= 2) { trexWanted = 2; trikeWanted = 2; }
        else if (currentDay == 3) { trexWanted = 3; trikeWanted = 1; }
        else { trexWanted = 1; trikeWanted = 1; }

        int trexCount = Mathf.Min(trexWanted, trexPool.Count);
        int trikeCount = Mathf.Min(trikeWanted, trikePool.Count);

        // Keep every regular day mixed and fill to four when the pools allow it.
        int target = Mathf.Min(bonesPerDay, remaining.Count);
        while (trexCount + trikeCount < target &&
               (trexPool.Count > trexCount || trikePool.Count > trikeCount))
        {
            if (trexCount <= trikeCount && trexPool.Count > trexCount) trexCount++;
            else if (trikePool.Count > trikeCount) trikeCount++;
            else if (trexPool.Count > trexCount) trexCount++;
            else break;
        }

        Shuffle(trexPool);
        Shuffle(trikePool);
        for (int i = 0; i < trexCount; i++) dayPlan.Add(trexPool[i]);
        for (int i = 0; i < trikeCount; i++) dayPlan.Add(trikePool[i]);
        Shuffle(dayPlan);

        for (int i = 0; i < dayPlan.Count; i++) remaining.Remove(dayPlan[i]);
    }

    void SpawnDayBones()
    {
        if (activeBonesRoot == null)
        {
            var root = new GameObject("ActiveBones");
            activeBonesRoot = root.transform;
        }

        int n = dayPlan.Count;
        for (int i = 0; i < n; i++)
        {
            var page = dayPlan[i];
            var prefab = Resources.Load<GameObject>("Bones/" + page.id);
            if (prefab == null)
            {
                Debug.LogError("[GameFlow] Missing bone prefab Resources/Bones/" + page.id);
                continue;
            }
            var go = Instantiate(prefab, activeBonesRoot);
            go.name = page.id;
            var bone = go.GetComponent<GameBone>();
            if (bone == null)
            {
                Debug.LogError("[GameFlow] Prefab has no GameBone: " + page.id);
                continue;
            }
            bone.Cache();
            bone.identified = false;
            if (bone.nameTag != null) bone.nameTag.gameObject.SetActive(false);

            Vector2 offset = CrateOffset(i, n);
            Vector3 pos = crateRoot != null ? crateRoot.position : new Vector3(2.3f, 0f, 0.4f);
            Quaternion rot = Quaternion.Euler(page.prepEuler);
            Vector3 scale = Vector3.one * boneDisplayScale;
            Vector3 startPos = new Vector3(pos.x + offset.x, 0.35f, pos.z + offset.y);
            FitBoneInsideCrate(bone, crateRoot, ref startPos, rot, ref scale);
            go.transform.position = startPos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            bone.SetPickable(false);
            dayBones.Add(bone);
            spawned.Add(go);
        }
    }

    static Vector2 CrateOffset(int index, int count)
    {
        if (count <= 2)
            return new Vector2(index == 0 ? -0.38f : 0.38f, 0f);
        switch (index)
        {
            case 0: return new Vector2(-0.52f, -0.31f);
            case 1: return new Vector2(0.52f, -0.31f);
            case 2: return new Vector2(-0.52f, 0.31f);
            default: return new Vector2(0.52f, 0.31f);
        }
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        UpdateCamera(dt);
        UpdateBoneFlight(dt);
        UpdateLid(dt);
        UpdateBook(dt);

        if (messageTimer > 0f) messageTimer -= dt;

        switch (state)
        {
            case State.Closed:
                UpdateHover();
                if (hoverCrate && Input.GetMouseButtonDown(0)) BeginOpening();
                break;

            case State.Opening:
                if (lidT >= 1f && !cameraMoving && !boneMoving)
                {
                    state = State.Inspecting;
                    SetBonesPickable(true);
                    hovered = null;
                }
                break;

            case State.Inspecting:
                UpdateHover();
                if (hovered != null && Input.GetMouseButtonDown(0))
                    BeginTake(hovered);
                break;

            case State.Taking:
                if (!boneMoving && !cameraMoving) FinishTake();
                break;

            case State.Cleaning:
                if (cleaning != null)
                {
                    currentCleanliness = cleaning.TotalCleanFraction;
                    if (!cleanAnnounced && cleaning.IsFullyClean)
                    {
                        cleanAnnounced = true;
                        ShowMessage("КОСТЬ ОЧИЩЕНА · ОТКРОЙТЕ АТЛАС", 3.2f);
                    }
                }
                if (tutorialActive) UpdateTutorialCleaning(dt);
                if (Input.GetKeyDown(KeyCode.B) ||
                    (Input.GetMouseButtonDown(0) && BookClicked()))
                    BeginBook();
                break;

            case State.Identifying:
                if (Input.GetKeyDown(KeyCode.Escape)) ReturnToCleaning();
                break;

            case State.Identified:
                if (!boneMoving)
                {
                    if (identifiedDwell > 0f)
                    {
                        identifiedDwell -= dt;
                        break;
                    }
                    if (daySolved >= dayPlan.Count)
                        BeginDaySummary();
                    else
                    {
                        MoveCamera(crateViewPosition, crateViewTarget, crateViewFov);
                        state = State.Returning;
                    }
                }
                break;

            case State.Returning:
                if (!cameraMoving)
                {
                    current = null;
                    currentPage = null;
                    hovered = null;
                    SetBonesPickable(true);
                    state = State.Inspecting;
                }
                break;
        }
    }

    // ------------------------------------------------------------- crate

    void UpdateHover()
    {
        hoverCrate = false;
        hovered = null;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            return;

        if (state == State.Closed)
        {
            if (crateRoot != null && hit.collider.transform.IsChildOf(crateRoot))
                hoverCrate = true;
            return;
        }

        if (state == State.Inspecting)
        {
            var bone = hit.collider.GetComponentInParent<GameBone>();
            if (bone != null && !bone.identified && bone.gameObject.activeInHierarchy)
                hovered = bone;
        }
    }

    void BeginOpening()
    {
        state = State.Opening;
        lidT = 0f;
        hoverCrate = false;
        hovered = null;
        SetBonesPickable(false);
        if (crateLight != null) crateLight.enabled = true;
        MoveCamera(crateViewPosition, crateViewTarget, crateViewFov);
        ShowMessage("ЯЩИК ОТКРЫТ · ВЫБЕРИТЕ КОСТЬ", 3.5f);
    }

    void UpdateLid(float dt)
    {
        bool open = state == State.Opening || state == State.Inspecting ||
                    state == State.Taking || state == State.Cleaning ||
                    state == State.Identifying || state == State.Identified ||
                    state == State.Returning;
        float target = open ? 1f : 0f;
        lidT = Mathf.MoveTowards(lidT, target, dt / Mathf.Max(0.01f, openDuration));
        SetLid(lidT);
    }

    void SetLid(float t)
    {
        if (crateLid == null) return;
        float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        crateLid.localRotation = lidClosed * Quaternion.Euler(lidOpenAngle * e, 0f, 0f);
    }

    // ------------------------------------------------------------- take / clean

    void BeginTake(GameBone bone)
    {
        if (bone == null) return;
        state = State.Taking;
        current = bone;
        currentPage = BoneCatalog.Get(bone.boneId);
        currentCleanliness = 0f;
        cleanAnnounced = false;
        hovered = null;
        hoverCrate = false;
        SetBonesPickable(false);

        Quaternion prepRot = Quaternion.Euler(bone.prepEuler);
        Quaternion crateRotation = bone.transform.rotation;
        Vector3 startPivot = bone.transform.position;
        Bounds startBounds = bone.WorldBounds();
        float startBottom = startPivot.y - startBounds.min.y;
        bone.transform.rotation = prepRot;

        Bounds b = bone.WorldBounds();
        Bounds padBounds = new Bounds(
            prepPad != null ? prepPad.position : Vector3.zero, Vector3.one * 0.2f);
        if (prepPad != null)
        {
            var padRenderer = prepPad.GetComponentInChildren<Renderer>();
            if (padRenderer != null) padBounds = padRenderer.bounds;
        }
        float padTop = padBounds.max.y;
        Vector3 padCenter = padBounds.center;
        Vector3 targetPos = bone.transform.position + new Vector3(
            padCenter.x - b.center.x,
            padTop - b.min.y,
            padCenter.z - b.center.z);
        bone.transform.rotation = crateRotation;

        float rimY = crateLid != null ? crateLid.position.y : startPivot.y + 0.85f;
        float peakPivotY = rimY + 0.20f + startBottom;
        float clearance = Mathf.Max(0.75f, peakPivotY - Mathf.Min(startPivot.y, targetPos.y));
        StartBoneFlight(targetPos, prepRot, bone.transform.localScale, flightDuration, 0.18f, clearance);
        MoveCamera(prepViewPosition, prepViewTarget, prepViewFov);
        ShowMessage("ОБРАЗЕЦ НА СТОЛЕ · СНИМИТЕ СЛОИ", 2.2f);
    }

    void FinishTake()
    {
        if (current == null) return;
        state = State.Cleaning;

        if (cleaning != null)
        {
            cleaning.enabled = true;
            cleaning.SetWorkView(prepViewPosition,
                Quaternion.LookRotation((prepViewTarget - prepViewPosition).normalized));
            cleaning.SetTarget(current.boneRenderer, current.boneMesh, current.transform,
                current.boneMaterial, null, current.partName);
            currentCleanliness = cleaning.TotalCleanFraction;
        }
        if (tools != null) tools.enabled = true;
        if (workLight != null) workLight.enabled = true;
        StartCoroutine(SelectDefaultTool());

        if (tutorialEnabled && !tutorialComplete && solved == 0)
            StartTutorial();
        else
            ShowMessage("ЗАЖМИТЕ ЛКМ И ВЕДИТЕ ПО КОСТИ · ИНСТРУМЕНТЫ НА ПОДНОСЕ", 3.4f);
    }

    // ------------------------------------------------------------- tutorial

    void StartTutorial()
    {
        tutorialActive = true;
        tutorialComplete = false;
        tutorialHintRevealed = false;
        tutorialStage = 0;
        tutorialStageTime = 0f;
        ShowMessage("ОБУЧЕНИЕ · ЗАЖМИТЕ ЛКМ И СНИМИТЕ ПЫЛЬ КИСТЬЮ", 4f);
    }

    void UpdateTutorialCleaning(float dt)
    {
        if (!tutorialActive || cleaning == null) return;
        tutorialStageTime += dt;

        if (tutorialStage == 0 && cleaning.DustCleared)
            AdvanceTutorial(1);
        else if (tutorialStage == 1 && cleaning.ClayCleared)
            AdvanceTutorial(2);
        else if (tutorialStage == 2 && cleaning.CrustCleared)
            AdvanceTutorial(3);
    }

    void AdvanceTutorial(int stage)
    {
        tutorialStage = stage;
        tutorialStageTime = 0f;
        if (stage == 1)
            ShowMessage("ПЫЛЬ СНЯТА · ЩЁЛКНИТЕ ПО СКРЕБКУ НА ПОДНОСЕ", 3.4f);
        else if (stage == 2)
            ShowMessage("ГЛИНА СНЯТА · ЩЁЛКНИТЕ ПО ЗУБИЛУ С МОЛОТКОМ", 3.4f);
        else if (stage == 3)
            ShowMessage("КОСТЬ ОЧИЩЕНА · ОТКРОЙТЕ АТЛАС СПРАВА ВНИЗУ", 4f);
    }

    void SkipTutorial()
    {
        if (!tutorialActive) return;
        tutorialActive = false;
        tutorialComplete = true;
        tutorialStage = 5;
        ShowMessage("ОБУЧЕНИЕ ПРОПУЩЕНО · ДЕЙСТВУЙТЕ САМОСТОЯТЕЛЬНО", 3f);
    }

    System.Collections.IEnumerator SelectDefaultTool()
    {
        yield return null;
        if (tools != null && state == State.Cleaning)
            tools.Select(0, true); // original 12fd172 cleaning order: brush first
    }

    void BeginBook()
    {
        if (state != State.Cleaning || current == null) return;
        if (tutorialActive && tutorialStage < 3)
        {
            ShowMessage("ОБУЧЕНИЕ · СНАЧАЛА СНИМИТЕ ВСЕ СЛОИ С КОСТИ", 3f);
            return;
        }
        if (cleaning != null)
        {
            currentCleanliness = cleaning.TotalCleanFraction;
            cleaning.enabled = false;
        }
        if (tools != null)
        {
            tools.ResetToShelf();
            tools.enabled = false;
        }
        if (workLight != null) workLight.enabled = false;
        state = State.Identifying;
        pageIndex = 0;
        if (tutorialActive)
        {
            tutorialStage = 4;
            tutorialStageTime = 0f;
            tutorialHintRevealed = false;
            // Open the correct chapter, but not the exact page: the player
            // still has to compare photographs and labels.
            if (currentPage != null && currentPage.chapter == BoneChapter.Triceratops)
                pageIndex = FirstTrikePage();
            ShowMessage("ОБУЧЕНИЕ · НАЙДИТЕ ЭТУ КОСТЬ В АТЛАСЕ", 3.5f);
        }
        else
        {
            ShowMessage("АТЛАС · НАЙДИТЕ ЭТУ КОСТЬ", 2.4f);
        }
    }

    void ReturnToCleaning()
    {
        if (state != State.Identifying || current == null) return;
        state = State.Cleaning;
        if (cleaning != null)
        {
            cleaning.enabled = true;
            cleaning.Resume();
        }
        if (tools != null) tools.enabled = true;
        if (workLight != null) workLight.enabled = true;
        StartCoroutine(SelectDefaultTool());
        if (tutorialActive && tutorialStage == 4)
        {
            tutorialStage = 3;
            tutorialStageTime = 0f;
            ShowMessage("ОБУЧЕНИЕ · ОТКРОЙТЕ АТЛАС, КОГДА БУДЕТЕ ГОТОВЫ", 2.5f);
        }
        else
        {
            ShowMessage("ПРОДОЛЖАЙТЕ ЧИСТКУ", 2.0f);
        }
    }

    bool BookClicked()
    {
        if (referenceBook == null || cam == null) return false;
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            return false;
        return hit.collider.transform.IsChildOf(referenceBook);
    }

    void UpdateBook(float dt)
    {
        if (bookLid == null) return;
        float target = state == State.Identifying ? 1f : 0f;
        bookT = Mathf.MoveTowards(bookT, target, dt / 0.4f);
        float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bookT));
        bookLid.localRotation = bookClosed * Quaternion.Euler(108f * e, 0f, 0f);
    }

    // ------------------------------------------------------------- identify

    void SubmitPage(BonePage page)
    {
        if (state != State.Identifying || current == null || page == null) return;

        if (page.reference)
        {
            ShowMessage("СПРАВОЧНАЯ СТРАНИЦА · ВЫБЕРИТЕ ОБРАЗЕЦ", 2.4f);
            return;
        }

        bool tutorialWasActive = tutorialActive;

        if (page.id == current.boneId)
        {
            float score = Mathf.Clamp01(currentCleanliness);
            solved++;
            daySolved++;
            allScores.Add(score);
            dayScores.Add(score);
            if (score < noteThreshold) dayNotes++;
            dayResults.Add(page.title + " — " + Pct(score) +
                (score < noteThreshold ? " · ПРИНЯТО С ЗАМЕЧАНИЕМ" : ""));

            current.identified = true;
            current.SetPickable(false);
            currentPage = page;
            state = State.Identified;

            string mark = score < noteThreshold ? "ПРИНЯТО С ЗАМЕЧАНИЕМ" : "ВЕРНО";
            if (tutorialWasActive)
            {
                tutorialActive = false;
                tutorialComplete = true;
                tutorialStage = 5;
                mark = "ОБУЧЕНИЕ ЗАВЕРШЕНО · " + mark;
            }
            ShowMessage(mark + " · " + page.title.ToUpperInvariant(), 3.6f);

            if (current.nameTag != null)
            {
                current.nameTag.gameObject.SetActive(true);
                var tmp = current.nameTag.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null)
                {
                    string text = page.TagText;
                    if (score < noteThreshold) text += "\nС ЗАМЕЧАНИЕМ";
                    tmp.text = text;
                }
            }

            int index = Mathf.Clamp(solved - 1, 0,
                Mathf.Max(0, finishedSlots != null ? finishedSlots.Length - 1 : 0));
            Transform slot = finishedSlots != null && finishedSlots.Length > 0
                ? finishedSlots[index] : null;
            Vector3 endPos = slot != null ? slot.position : current.transform.position;
            Quaternion endRot = (slot != null ? slot.rotation : Quaternion.identity) *
                                Quaternion.Euler(page.prepEuler);
            Vector3 endScale = current.transform.localScale;
            FitBoneInsideCrate(current, finishedCrate, ref endPos, endRot, ref endScale);

            StartBoneFlight(endPos, endRot, endScale, 1.0f, 0.12f, 0f);
            identifiedDwell = 2.4f;
            MoveCamera(finishedViewPosition, finishedViewTarget, finishedViewFov);
        }
        else
        {
            dayWrongAttempts++;
            allWrongAttempts++;
            string wrong = "НЕВЕРНО · " + page.title.ToUpperInvariant() +
                           " · ИЩИТЕ ДРУГУЮ СТРАНИЦУ";
            if (tutorialWasActive && !string.IsNullOrEmpty(CurrentHint))
                wrong += " · ПОДСКАЗКА: " + CurrentHint.ToUpperInvariant();
            ShowMessage(wrong, tutorialWasActive ? 5.0f : 3.0f);
        }
    }

    Bounds CrateInterior(Transform crate)
    {
        // Conservative fallback matching the two collection crates in the scene.
        Vector3 min = new Vector3(-3.24f, 0.11f, -0.19f);
        Vector3 max = new Vector3(-1.36f, 0.84f, 0.99f);
        if (crate != null)
        {
            Renderer floor = null;
            Renderer hay = null;
            float top = 0.86f;
            foreach (var r in crate.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "CrateFloorIn") floor = r;
                else if (r.name == "HayBed") hay = r;
                else if (r.name.StartsWith("Wall"))
                    top = Mathf.Min(top, r.bounds.max.y - 0.02f);
            }
            if (floor != null)
            {
                Bounds b = floor.bounds;
                min.x = b.min.x + 0.02f;
                max.x = b.max.x - 0.02f;
                min.z = b.min.z + 0.02f;
                max.z = b.max.z - 0.02f;
                min.y = b.max.y;
            }
            if (hay != null) min.y = Mathf.Max(min.y, hay.bounds.max.y + 0.002f);
            max.y = top;
        }
        return new Bounds((min + max) * 0.5f, max - min);
    }

    Bounds FinishedCrateInterior()
    {
        return CrateInterior(finishedCrate);
    }

    void FitBoneInsideCrate(GameBone bone, Transform crate, ref Vector3 position,
                            Quaternion rotation, ref Vector3 scale)
    {
        if (bone == null) return;
        Bounds room = CrateInterior(crate);
        const float margin = 0.006f;

        Vector3 oldPos = bone.transform.position;
        Quaternion oldRot = bone.transform.rotation;
        Vector3 oldScale = bone.transform.localScale;
        bone.transform.position = position;
        bone.transform.rotation = rotation;
        bone.transform.localScale = scale;

        Bounds b = bone.WorldBounds();

        float fitX = (room.size.x - margin * 2f) / Mathf.Max(0.001f, b.size.x);
        float fitY = (room.size.y - margin * 2f) / Mathf.Max(0.001f, b.size.y);
        float fitZ = (room.size.z - margin * 2f) / Mathf.Max(0.001f, b.size.z);
        float fit = Mathf.Min(1f, Mathf.Min(fitX, Mathf.Min(fitY, fitZ)));
        if (fit < 1f)
        {
            scale *= fit;
            bone.transform.localScale = scale;
            b = bone.WorldBounds();
        }

        Vector3 shift = Vector3.zero;
        if (b.min.x < room.min.x + margin)
            shift.x = room.min.x + margin - b.min.x;
        else if (b.max.x > room.max.x - margin)
            shift.x = room.max.x - margin - b.max.x;
        if (b.min.z < room.min.z + margin)
            shift.z = room.min.z + margin - b.min.z;
        else if (b.max.z > room.max.z - margin)
            shift.z = room.max.z - margin - b.max.z;
        shift.y = room.min.y + margin - b.min.y;

        position += shift;
        bone.transform.position = oldPos;
        bone.transform.rotation = oldRot;
        bone.transform.localScale = oldScale;
    }

    // ------------------------------------------------------------- day / final

    void BeginDaySummary()
    {
        state = State.DaySummary;
        current = null;
        currentPage = null;
        dayAverage = Average(dayScores);
        allAverage = Average(allScores);
        allNotes = 0;
        for (int i = 0; i < allScores.Count; i++)
            if (allScores[i] < noteThreshold) allNotes++;
        summaryIsFinal = solved >= totalBones;
        if (crateLight != null) crateLight.enabled = false;
        if (workLight != null) workLight.enabled = false;
        SetBonesPickable(false);
    }

    void NextDay()
    {
        if (state != State.DaySummary) return;
        if (summaryIsFinal)
        {
            state = State.Final;
            return;
        }
        currentDay++;
        StartDay();
    }

    void Restart()
    {
        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
    }

    static float Average(List<float> list)
    {
        if (list == null || list.Count == 0) return 0f;
        float sum = 0f;
        for (int i = 0; i < list.Count; i++) sum += list[i];
        return sum / list.Count;
    }

    static string Pct(float value)
    {
        return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
    }

    static string Grade(float average)
    {
        if (average >= 0.90f) return "ОТЛИЧНО";
        if (average >= 0.75f) return "ХОРОШО";
        if (average >= 0.50f) return "УДОВЛЕТВОРИТЕЛЬНО";
        return "С ЗАМЕЧАНИЯМИ";
    }

    static string FinalRank(float average, int errors)
    {
        int rank = average >= 0.90f ? 1 : (average >= 0.75f ? 2 : (average >= 0.50f ? 3 : 4));
        if (errors > 8 && rank < 4) rank++;
        if (rank == 1) return "ХРАНИТЕЛЬ I РАЗРЯДА";
        if (rank == 2) return "ХРАНИТЕЛЬ II РАЗРЯДА";
        if (rank == 3) return "ХРАНИТЕЛЬ III РАЗРЯДА";
        return "ИСПЫТАТЕЛЬНЫЙ СРОК";
    }

    // ------------------------------------------------------------- motion

    void SetBonesPickable(bool on)
    {
        for (int i = 0; i < dayBones.Count; i++)
        {
            if (dayBones[i] == null) continue;
            dayBones[i].SetPickable(on && !dayBones[i].identified);
        }
    }

    void StartBoneFlight(Vector3 endPos, Quaternion endRot, Vector3 endScale,
                         float duration, float arc, float crateClearance = 0f)
    {
        if (current == null) return;
        boneStartPos = current.transform.position;
        boneStartRot = current.transform.rotation;
        boneStartScale = current.transform.localScale;
        boneEndPos = endPos;
        boneEndRot = endRot;
        boneEndScale = endScale;
        boneTime = Mathf.Max(0.01f, duration);
        boneT = 0f;
        boneArc = arc;
        boneClearance = crateClearance;
        boneMoving = true;
    }

    void UpdateBoneFlight(float dt)
    {
        if (!boneMoving || current == null) return;

        boneT = Mathf.Min(1f, boneT + dt / boneTime);
        if (boneClearance > 0.001f)
        {
            const float liftEnd = 0.34f;
            const float moveEnd = 0.70f;
            float eMove = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(liftEnd, moveEnd, boneT));
            float lift = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(0f, liftEnd, boneT));
            float lower = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(moveEnd, 1f, boneT));

            Vector3 position = Vector3.Lerp(boneStartPos, boneEndPos, eMove);
            position.y = Mathf.Lerp(boneStartPos.y, boneEndPos.y, eMove)
                + boneClearance * lift * (1f - lower);
            current.transform.position = position;
            current.transform.rotation = Quaternion.Slerp(boneStartRot, boneEndRot, eMove);
            current.transform.localScale = Vector3.Lerp(boneStartScale, boneEndScale, eMove);
        }
        else
        {
            float e = Mathf.SmoothStep(0f, 1f, boneT);
            Vector3 arc = Vector3.up * Mathf.Sin(boneT * Mathf.PI) * boneArc;
            current.transform.position = Vector3.Lerp(boneStartPos, boneEndPos, e) + arc;
            current.transform.rotation = Quaternion.Slerp(boneStartRot, boneEndRot, e);
            current.transform.localScale = Vector3.Lerp(boneStartScale, boneEndScale, e);
        }

        if (boneT >= 1f)
        {
            current.transform.position = boneEndPos;
            current.transform.rotation = boneEndRot;
            current.transform.localScale = boneEndScale;
            boneMoving = false;
        }
    }

    void MoveCamera(Vector3 pos, Vector3 target, float fov)
    {
        if (cam == null) return;
        camStartPos = cam.transform.position;
        camStartRot = cam.transform.rotation;
        camStartFov = cam.fieldOfView;
        camEndPos = pos;
        camEndRot = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
        camEndFov = fov;
        cameraT = 0f;
        cameraTime = Mathf.Max(0.01f, cameraDuration);
        cameraMoving = true;
    }

    void SetCamera(Vector3 pos, Vector3 target, float fov)
    {
        if (cam == null) return;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
    }

    void UpdateCamera(float dt)
    {
        if (!cameraMoving || cam == null) return;
        cameraT = Mathf.Min(1f, cameraT + dt / cameraTime);
        float e = Mathf.SmoothStep(0f, 1f, cameraT);
        cam.transform.position = Vector3.Lerp(camStartPos, camEndPos, e);
        cam.transform.rotation = Quaternion.Slerp(camStartRot, camEndRot, e);
        cam.fieldOfView = Mathf.Lerp(camStartFov, camEndFov, e);
        if (cameraT >= 1f)
        {
            cam.transform.position = camEndPos;
            cam.transform.rotation = camEndRot;
            cam.fieldOfView = camEndFov;
            cameraMoving = false;
        }
    }

    void ShowMessage(string text, float duration)
    {
        message = text;
        messageTimer = duration;
    }

    // ------------------------------------------------------------- HUD

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.fontSize = 14;
        panelStyle.alignment = TextAnchor.UpperLeft;
        panelStyle.padding = new RectOffset(14, 14, 12, 12);
        panelStyle.normal.textColor = new Color(0.93f, 0.89f, 0.79f);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 18;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(0.90f, 0.74f, 0.45f);

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 14;
        bodyStyle.wordWrap = true;
        bodyStyle.normal.textColor = new Color(0.90f, 0.86f, 0.76f);

        smallStyle = new GUIStyle(bodyStyle);
        smallStyle.fontSize = 12;
        smallStyle.normal.textColor = new Color(0.76f, 0.72f, 0.64f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 16;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleCenter;

        messageStyle = new GUIStyle(GUI.skin.label);
        messageStyle.fontSize = 18;
        messageStyle.fontStyle = FontStyle.Bold;
        messageStyle.alignment = TextAnchor.MiddleCenter;
        messageStyle.wordWrap = true;
        messageStyle.normal.textColor = new Color(1f, 0.90f, 0.66f);

        Font bookFont = null;
        try
        {
            bookFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Georgia", "Cambria", "Times New Roman", "Arial" }, 20);
        }
        catch { }

        bookTitleStyle = new GUIStyle(GUI.skin.label);
        bookTitleStyle.font = bookFont;
        bookTitleStyle.fontSize = 25;
        bookTitleStyle.fontStyle = FontStyle.Bold;
        bookTitleStyle.alignment = TextAnchor.MiddleCenter;
        bookTitleStyle.wordWrap = true;
        bookTitleStyle.normal.textColor = new Color(0.22f, 0.13f, 0.07f);

        bookBodyStyle = new GUIStyle(GUI.skin.label);
        bookBodyStyle.font = bookFont;
        bookBodyStyle.fontSize = 15;
        bookBodyStyle.wordWrap = true;
        bookBodyStyle.alignment = TextAnchor.UpperLeft;
        bookBodyStyle.normal.textColor = new Color(0.16f, 0.09f, 0.045f);
        bookBodyStyle.hover.textColor = bookBodyStyle.normal.textColor;
        bookBodyStyle.active.textColor = bookBodyStyle.normal.textColor;

        bookSmallStyle = new GUIStyle(GUI.skin.label);
        bookSmallStyle.font = bookFont;
        bookSmallStyle.fontSize = 13;
        bookSmallStyle.fontStyle = FontStyle.Italic;
        bookSmallStyle.alignment = TextAnchor.MiddleCenter;
        bookSmallStyle.wordWrap = true;
        bookSmallStyle.normal.textColor = new Color(0.45f, 0.16f, 0.10f);

        bookButtonStyle = new GUIStyle(GUI.skin.button);
        bookButtonStyle.font = bookFont;
        bookButtonStyle.fontSize = 15;
        bookButtonStyle.fontStyle = FontStyle.Bold;
        bookButtonStyle.alignment = TextAnchor.MiddleCenter;
        bookButtonStyle.normal.textColor = new Color(0.30f, 0.12f, 0.06f);

        bookActionStyle = new GUIStyle(GUI.skin.button);
        bookActionStyle.font = bookFont;
        bookActionStyle.fontSize = 18;
        bookActionStyle.fontStyle = FontStyle.Bold;
        bookActionStyle.alignment = TextAnchor.MiddleCenter;
        bookActionStyle.normal.textColor = Color.white;
        bookActionStyle.hover.textColor = Color.white;
        bookActionStyle.active.textColor = Color.white;

        summaryTitleStyle = new GUIStyle(bookTitleStyle);
        summaryTitleStyle.fontSize = 33;
        summaryTitleStyle.alignment = TextAnchor.MiddleCenter;

        summaryBodyStyle = new GUIStyle(bookBodyStyle);
        summaryBodyStyle.fontSize = 16;
        summaryBodyStyle.alignment = TextAnchor.UpperLeft;

        summarySmallStyle = new GUIStyle(bookSmallStyle);
        summarySmallStyle.fontSize = 13;
        summarySmallStyle.fontStyle = FontStyle.Normal;
        summarySmallStyle.alignment = TextAnchor.UpperLeft;

        summaryButtonStyle = new GUIStyle(GUI.skin.button);
        summaryButtonStyle.font = bookFont;
        summaryButtonStyle.fontSize = 18;
        summaryButtonStyle.fontStyle = FontStyle.Bold;
        summaryButtonStyle.normal.textColor = new Color(0.30f, 0.12f, 0.06f);

        summaryAccentStyle = new GUIStyle(bookTitleStyle);
        summaryAccentStyle.fontSize = 22;
        summaryAccentStyle.alignment = TextAnchor.MiddleLeft;
        summaryAccentStyle.normal.textColor = new Color(0.50f, 0.13f, 0.05f);

        summaryActionStyle = new GUIStyle(bookActionStyle);
        summaryActionStyle.fontSize = 19;

        tutorialTitleStyle = new GUIStyle(titleStyle);
        tutorialTitleStyle.fontSize = 16;
        tutorialBodyStyle = new GUIStyle(bodyStyle);
        tutorialBodyStyle.fontSize = 13;
        tutorialBodyStyle.wordWrap = true;
        tutorialSmallStyle = new GUIStyle(smallStyle);
        tutorialSmallStyle.fontSize = 11;
        tutorialSmallStyle.alignment = TextAnchor.MiddleCenter;
        tutorialButtonStyle = new GUIStyle(GUI.skin.button);
        tutorialButtonStyle.fontSize = 11;
        tutorialButtonStyle.fontStyle = FontStyle.Bold;
        tutorialButtonStyle.normal.textColor = new Color(0.95f, 0.88f, 0.72f);
        tutorialHintStyle = new GUIStyle(GUI.skin.button);
        tutorialHintStyle.font = bookFont;
        tutorialHintStyle.fontSize = 13;
        tutorialHintStyle.fontStyle = FontStyle.Bold;
        tutorialHintStyle.normal.textColor = new Color(0.30f, 0.12f, 0.06f);
        tutorialPulseStyle = new GUIStyle(titleStyle);
        tutorialPulseStyle.fontSize = 12;
        tutorialPulseStyle.alignment = TextAnchor.MiddleCenter;
        tutorialPulseStyle.normal.textColor = new Color(1f, 0.84f, 0.48f);
    }

    void OnGUI()
    {
        if (!showHud) return;
        EnsureStyles();

        if (state == State.Identifying) DrawAtlas();
        if (state == State.DaySummary) DrawSummary(false);
        if (state == State.Final) DrawSummary(true);
        if (state == State.Closed || state == State.Opening || state == State.Inspecting ||
            state == State.Taking || state == State.Cleaning || state == State.Returning)
            DrawHud();
        if (state == State.Cleaning && tutorialActive) DrawTutorialCleaning();

        if (messageTimer > 0f && !string.IsNullOrEmpty(message))
        {
            float w = Mathf.Min(Screen.width - 80f, 900f);
            var r = new Rect(Screen.width * 0.5f - w * 0.5f, 18f, w, 64f);
            GUI.color = new Color(0.06f, 0.045f, 0.03f, 0.78f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 12, r.y + 8, r.width - 24, r.height - 16), message, messageStyle);
        }
    }

    void DrawHud()
    {
        // Deliberately minimal: the scene, the paper instruction note and the
        // first-bone tutorial carry the information. Only the two functional
        // controls remain on the player's screen.
        if (state != State.Cleaning) return;

        var b = new Rect(Screen.width - 270f, Screen.height - 92f, 254f, 52f);
        if (GUI.Button(b, "ОТКРЫТЬ АТЛАС", buttonStyle)) BeginBook();

        var reset = new Rect(Screen.width - 270f, Screen.height - 160f, 254f, 28f);
        GUI.backgroundColor = new Color(0.33f, 0.23f, 0.15f);
        if (GUI.Button(reset, "СБРОС ВИДА", tutorialButtonStyle) && cleaning != null)
            cleaning.ResetView();
        GUI.backgroundColor = Color.white;

        if (cleaning != null && cleaning.IsFullyClean &&
            !(tutorialActive && tutorialStage == 3))
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            DrawPulseOutline(new Rect(b.x - 3, b.y - 3, b.width + 6, b.height + 6),
                2f, new Color(1f, 0.72f, 0.28f, 0.35f + 0.45f * pulse));
        }
    }

    // ------------------------------------------------------------- tutorial UI

    void DrawTutorialCleaning()
    {
        float s = Mathf.Clamp(Screen.height / 1080f, 0.82f, 1.15f);
        float w = Mathf.Min(Screen.width * 0.37f, 560f * s);
        float h = 172f * s;
        var card = new Rect(18f * s, Screen.height - h - 20f * s, w, h);

        GUI.color = new Color(0f, 0f, 0f, 0.34f);
        GUI.DrawTexture(new Rect(card.x + 5, card.y + 7, card.width, card.height),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.075f, 0.05f, 0.032f, 0.92f);
        GUI.DrawTexture(card, Texture2D.whiteTexture);
        GUI.color = new Color(0.78f, 0.48f, 0.18f, 1f);
        GUI.DrawTexture(new Rect(card.x, card.y, 4f * s, card.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float x = card.x + 18f * s;
        float y = card.y + 12f * s;
        float tw = card.width - 36f * s;

        int step = Mathf.Clamp(tutorialStage, 0, 3) + 1;
        GUI.Label(new Rect(x, y, tw - 112f * s, 24f * s),
            "ОБУЧЕНИЕ · " + step + " / 4", tutorialTitleStyle);

        string body;
        if (tutorialStage == 0)
            body = "Зажмите ЛКМ и проведите кистью по кости. Снимите слой пыли.";
        else if (tutorialStage == 1)
            body = "Пыль снята. Щёлкните по скребку на подносе справа и снимите глину.";
        else if (tutorialStage == 2)
            body = "Глина снята. Щёлкните по зубилу с молотком и снимайте матрицу.";
        else
            body = "Кость очищена. Откройте атлас кнопкой внизу справа или щёлкните по книге на столе.";
        GUI.Label(new Rect(x, y + 28f * s, tw, 48f * s), body, tutorialBodyStyle);

        float chipY = card.y + card.height - 38f * s;
        float chipGap = 8f * s;
        float chipW = (tw - chipGap * 2f) / 3f;
        DrawTutorialChip(new Rect(x, chipY, chipW, 25f * s), "ПЫЛЬ",
            cleaning != null && cleaning.DustCleared, tutorialStage == 0);
        DrawTutorialChip(new Rect(x + chipW + chipGap, chipY, chipW, 25f * s), "ГЛИНА",
            cleaning != null && cleaning.ClayCleared, tutorialStage == 1);
        DrawTutorialChip(new Rect(x + (chipW + chipGap) * 2f, chipY, chipW, 25f * s), "МАТРИЦА",
            cleaning != null && cleaning.CrustCleared, tutorialStage == 2);

        GUI.backgroundColor = new Color(0.38f, 0.24f, 0.13f);
        if (GUI.Button(new Rect(card.xMax - 112f * s, card.y + 10f * s,
                                96f * s, 23f * s), "ПРОПУСТИТЬ", tutorialButtonStyle))
            SkipTutorial();
        GUI.backgroundColor = Color.white;

        if (tutorialStage == 3)
        {
            var atlasButton = new Rect(Screen.width - 270f, Screen.height - 92f, 254f, 52f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            GUI.color = new Color(1f, 0.72f, 0.28f, 0.45f + 0.45f * pulse);
            GUI.DrawTexture(new Rect(atlasButton.x - 4, atlasButton.y - 4,
                atlasButton.width + 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(atlasButton.x - 4, atlasButton.yMax + 2,
                atlasButton.width + 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(atlasButton.x - 4, atlasButton.y - 4,
                2, atlasButton.height + 8), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(atlasButton.xMax + 2, atlasButton.y - 4,
                2, atlasButton.height + 8), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(atlasButton.x, atlasButton.y - 30f,
                atlasButton.width, 24f), "НАЖМИТЕ СЮДА", tutorialPulseStyle);
        }
    }

    void DrawTutorialChip(Rect rect, string label, bool done, bool active)
    {
        Color bg = done
            ? new Color(0.22f, 0.36f, 0.18f, 0.95f)
            : (active ? new Color(0.55f, 0.30f, 0.10f, 0.95f)
                      : new Color(0.18f, 0.14f, 0.10f, 0.90f));
        GUI.color = bg;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        if (active && !done)
        {
            GUI.color = new Color(1f, 0.72f, 0.32f, 0.90f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
        GUI.Label(rect, done ? "✓ " + label : label, tutorialSmallStyle);
    }

    void DrawPulseOutline(Rect rect, float thickness, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness),
            Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // ------------------------------------------------------------- atlas UI

    Texture2D AtlasTexture(string id)
    {
        Texture2D tex;
        if (atlasCache.TryGetValue(id, out tex)) return tex;
        tex = Resources.Load<Texture2D>("Atlas/" + id);
        atlasCache[id] = tex;
        return tex;
    }

    void DrawAtlas()
    {
        if (currentPage == null && current != null)
            currentPage = BoneCatalog.Get(current.boneId);

        float s = Mathf.Clamp(Screen.height / 1080f, 0.80f, 1.18f);
        float w = Mathf.Min(Screen.width - 50f, 1280f * s);
        float h = Mathf.Min(Screen.height - 50f, 780f * s);
        var book = new Rect(Screen.width * 0.5f - w * 0.5f,
                            Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = new Color(0.15f, 0.075f, 0.04f, 1f);
        GUI.DrawTexture(new Rect(book.x - 8, book.y - 8, book.width + 16, book.height + 16),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.88f, 0.83f, 0.71f, 1f);
        GUI.DrawTexture(book, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var page = BoneCatalog.Pages[Mathf.Clamp(pageIndex, 0, BoneCatalog.Count - 1)];

        // Chapter tabs
        float tabW = 232f * s;
        var tabTrex = new Rect(book.x + 26f * s, book.y + 12f * s, tabW, 34f * s);
        var tabTrike = new Rect(tabTrex.xMax + 10f * s, tabTrex.y, tabW, 34f * s);
        GUI.color = page.chapter == BoneChapter.Trex
            ? new Color(0.60f, 0.18f, 0.08f) : new Color(0.30f, 0.22f, 0.14f, 0.70f);
        if (GUI.Button(tabTrex, "ГЛАВА I · ТИРАННОЗАВР", bookButtonStyle))
            pageIndex = 0;
        GUI.color = page.chapter == BoneChapter.Triceratops
            ? new Color(0.60f, 0.18f, 0.08f) : new Color(0.30f, 0.22f, 0.14f, 0.70f);
        if (GUI.Button(tabTrike, "ГЛАВА II · ТРИЦЕРАТОПС", bookButtonStyle))
            pageIndex = FirstTrikePage();
        GUI.color = Color.white;

        GUI.Label(new Rect(book.xMax - 250f * s, book.y + 14f * s, 220f * s, 32f * s),
            "СТРАНИЦА " + (pageIndex + 1) + " / " + BoneCatalog.Count, bookSmallStyle);

        if (tutorialActive && tutorialStage == 4 && currentPage != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            Rect correctTab = currentPage.chapter == BoneChapter.Trex ? tabTrex : tabTrike;
            DrawPulseOutline(correctTab, 3f * s,
                new Color(1f, 0.68f, 0.24f, 0.45f + 0.45f * pulse));
            GUI.Label(new Rect(book.x + book.width * 0.5f - 150f * s,
                book.y + 14f * s, 300f * s, 30f * s),
                "ОБУЧЕНИЕ · 4 / 4", bookSmallStyle);
        }

        // Two pages
        float spine = 14f * s;
        float pageW = (book.width - 60f * s - spine) * 0.5f;
        float pageY = book.y + 58f * s;
        float pageH = book.height - 148f * s;
        var left = new Rect(book.x + 26f * s, pageY, pageW, pageH);
        var right = new Rect(left.xMax + spine, pageY, pageW, pageH);

        GUI.color = new Color(0.37f, 0.27f, 0.16f, 0.55f);
        GUI.DrawTexture(new Rect(left.xMax, pageY, spine, pageH), Texture2D.whiteTexture);
        GUI.color = new Color(0.25f, 0.16f, 0.09f, 0.25f);
        GUI.DrawTexture(new Rect(left.x, left.y, 1, left.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(right.xMax - 1, right.y, 1, right.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Left: clean plate
        float pad = 24f * s;
        var plate = new Rect(left.x + pad, left.y + pad, left.width - pad * 2,
                             left.height - pad * 2 - 26f * s);
        DrawPhotoPlate(plate, AtlasTexture(page.id), 5f);
        GUI.Label(new Rect(left.x + pad, left.yMax - 30f * s, left.width - pad * 2, 24f * s),
            "ЧИСТЫЙ ОБРАЗЕЦ · " + page.SpeciesName, bookSmallStyle);

        // Right: text
        GUI.color = Color.white;
        float x = right.x + pad;
        float y = right.y + 18f * s;
        float tw = right.width - pad * 2;
        bool tutorialPage = tutorialActive && tutorialStage == 4;
        if (tutorialPage)
        {
            GUI.Label(new Rect(x, y, tw, 22f * s),
                "СРАВНИТЕ ФОРМУ, КРАЯ И ПОДПИСЬ НА СТРАНИЦЕ", bookSmallStyle);
            y += 24f * s;
        }
        else
        {
            GUI.Label(new Rect(x, y, tw, 22f * s),
                page.chapter == BoneChapter.Trex ? "ГЛАВА I · ТИРАННОЗАВР" : "ГЛАВА II · ТРИЦЕРАТОПС",
                bookSmallStyle);
            y += 24f * s;
        }
        bookTitleStyle.fontSize = page.title.Length > 24 ? 20 : 25;
        GUI.Label(new Rect(x, y, tw, 66f * s), page.title, bookTitleStyle);
        y += 70f * s;
        GUI.Label(new Rect(x, y, tw, 24f * s), page.latin + " · " + page.epoch, bookSmallStyle);
        y += 32f * s;
        GUI.Label(new Rect(x, y, tw, 190f * s), page.description, bookBodyStyle);
        y += 196f * s;

        if (page.reference)
        {
            GUI.color = new Color(0.45f, 0.16f, 0.10f, 0.85f);
            GUI.Label(new Rect(x, y, tw, 28f * s), "СПРАВОЧНАЯ СТРАНИЦА · В ЧИСТКУ НЕ ПОСТУПАЕТ",
                bookSmallStyle);
            GUI.color = Color.white;
        }
        else if (tutorialPage)
        {
            if (!tutorialHintRevealed)
            {
                if (GUI.Button(new Rect(x, y, 148f * s, 30f * s), "ПОДСКАЗКА", tutorialHintStyle))
                    tutorialHintRevealed = true;
                GUI.Label(new Rect(x + 158f * s, y, tw - 158f * s, 30f * s),
                    "НЕ НАШЛИ? ОТКРОЙТЕ ПОДСКАЗКУ.", bookSmallStyle);
            }
            else
            {
                GUI.Label(new Rect(x, y, tw, 54f * s), "ПОДСКАЗКА: " + CurrentHint,
                    bookBodyStyle);
            }
        }
        else
        {
            GUI.Label(new Rect(x, y, tw, 26f * s), "СРАВНИТЕ ФОРМУ, КРАЯ И РЕЛЬЕФ КОСТИ.",
                bookSmallStyle);
        }

        float btnW = tw;
        var identify = new Rect(x, right.yMax - 104f * s, btnW, 48f * s);
        GUI.enabled = page.playable;
        GUI.backgroundColor = new Color(0.55f, 0.18f, 0.08f);
        if (GUI.Button(identify, "ПОДТВЕРДИТЬ СТРАНИЦУ", bookActionStyle))
            SubmitPage(page);
        GUI.enabled = true;

        GUI.backgroundColor = new Color(0.33f, 0.23f, 0.15f);
        var back = new Rect(x, right.yMax - 50f * s, btnW, 38f * s);
        if (GUI.Button(back, "ВЕРНУТЬСЯ К ЧИСТКЕ", bookActionStyle))
            ReturnToCleaning();
        GUI.backgroundColor = Color.white;

        // Navigation
        float navY = book.yMax - 54f * s;
        if (GUI.Button(new Rect(book.x + 26f * s, navY, 160f * s, 36f * s), "◀ НАЗАД", bookButtonStyle))
            pageIndex = (pageIndex - 1 + BoneCatalog.Count) % BoneCatalog.Count;
        if (GUI.Button(new Rect(book.xMax - 186f * s, navY, 160f * s, 36f * s), "ВПЕРЁД ▶", bookButtonStyle))
            pageIndex = (pageIndex + 1) % BoneCatalog.Count;

        // Contents
        float cw = (book.width - 80f * s) / BoneCatalog.Count;
        for (int i = 0; i < BoneCatalog.Count; i++)
        {
            var cr = new Rect(book.x + 40f * s + i * cw, book.yMax - 96f * s,
                              cw - 2f, 24f * s);
            GUI.color = i == pageIndex
                ? new Color(0.62f, 0.18f, 0.07f)
                : (BoneCatalog.Pages[i].chapter == BoneChapter.Trex
                    ? new Color(0.32f, 0.23f, 0.14f, 0.70f)
                    : new Color(0.31f, 0.34f, 0.23f, 0.70f));
            if (GUI.Button(cr, (i + 1).ToString(), bookSmallStyle)) pageIndex = i;
        }
        GUI.color = Color.white;
    }

    int FirstTrikePage()
    {
        for (int i = 0; i < BoneCatalog.Count; i++)
            if (BoneCatalog.Pages[i].chapter == BoneChapter.Triceratops) return i;
        return 0;
    }

    void DrawIdentifiedCard()
    {
        if (currentPage == null) return;
        float s = Mathf.Clamp(Screen.height / 1080f, 0.80f, 1.18f);
        float w = 470f * s;
        float h = 104f * s;
        var card = new Rect(Screen.width * 0.5f - w * 0.5f,
                            Screen.height - h - 34f * s, w, h);
        GUI.color = new Color(0f, 0f, 0f, 0.30f);
        GUI.DrawTexture(new Rect(card.x + 6, card.y + 8, card.width, card.height),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.93f, 0.88f, 0.77f, 0.98f);
        GUI.DrawTexture(card, Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(card.x + 18f * s, card.y + 10f * s,
                                     card.width - 36f * s, card.height - 20f * s));
        GUILayout.Label("БИРКА · " + currentPage.title.ToUpperInvariant(), bookSmallStyle);
        GUILayout.Label(currentPage.SpeciesName + " · " + Pct(currentCleanliness),
            summaryAccentStyle);
        if (currentCleanliness < noteThreshold)
            GUILayout.Label("ПРИНЯТО С ЗАМЕЧАНИЕМ", bookSmallStyle);
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------- summary UI

    void DrawSummary(bool final)
    {
        float s = Mathf.Clamp(Screen.height / 1080f, 0.80f, 1.18f);
        float w = Mathf.Min(Screen.width - 60f, 980f * s);
        float h = Mathf.Min(Screen.height - 60f, 760f * s);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f,
                             Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.color = new Color(0f, 0f, 0f, 0.62f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = new Color(0.15f, 0.075f, 0.04f, 1f);
        GUI.DrawTexture(new Rect(panel.x - 9, panel.y - 9, panel.width + 18, panel.height + 18),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.89f, 0.84f, 0.72f, 1f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float p = 38f * s;
        GUILayout.BeginArea(new Rect(panel.x + p, panel.y + p, panel.width - p * 2,
                                     panel.height - p * 2));

        if (!final)
        {
            GUILayout.Label("СТАТИСТИКА ЗА ДЕНЬ", summaryTitleStyle);
            GUILayout.Label("ДЕНЬ " + currentDay + " · СМЕНА ЗАВЕРШЕНА", bookSmallStyle);
            GUILayout.Space(14f * s);
            GUILayout.Label("Принято костей: " + daySolved + " из " + dayPlan.Count +
                            "   ·   всего в коллекции: " + solved + " / " + totalBones,
                summaryBodyStyle);
            GUILayout.Label("Средняя чистота за день: " + Pct(dayAverage) +
                            "   ·   за смену: " + Pct(allAverage), summaryBodyStyle);
            GUILayout.Label("С замечанием за день: " + dayNotes +
                            "   ·   ошибок за день: " + dayWrongAttempts, summaryBodyStyle);
            GUILayout.Label("Ошибки сверки за смену: " + allWrongAttempts, summaryBodyStyle);
            GUILayout.Space(6f * s);
            GUILayout.Label("ОЦЕНКА ДНЯ: " + Grade(dayAverage), summaryAccentStyle);
            GUILayout.Space(12f * s);
            GUILayout.Label("КОСТИ ЭТОГО ДНЯ", bookSmallStyle);
            for (int i = 0; i < dayResults.Count; i++)
                GUILayout.Label("• " + dayResults[i], summarySmallStyle);
            GUILayout.Space(10f * s);

            if (solved >= mainBones && solved < totalBones)
            {
                GUILayout.Label("ОСНОВНОЕ ПРОХОЖДЕНИЕ ЗАВЕРШЕНО · ОСТАЛОСЬ " +
                                (totalBones - solved) + " КОСТИ", summaryAccentStyle);
            }
            GUILayout.FlexibleSpace();
            string button = solved >= totalBones
                ? "ИТОГОВОЕ ЗАКЛЮЧЕНИЕ"
                : (solved >= mainBones ? "ПРОДОЛЖИТЬ РАБОТУ · ОСТАВШИЕСЯ КОСТИ" : "СЛЕДУЮЩИЙ ДЕНЬ");
            GUI.backgroundColor = new Color(0.55f, 0.18f, 0.08f);
            if (GUILayout.Button(button, summaryActionStyle, GUILayout.Height(54f * s)))
                NextDay();
            GUI.backgroundColor = Color.white;
        }
        else
        {
            GUILayout.Label("СМЕНА ЗАВЕРШЕНА", summaryTitleStyle);
            GUILayout.Label("ИТОГОВОЕ ЗАКЛЮЧЕНИЕ ХРАНИТЕЛЯ", bookSmallStyle);
            GUILayout.Space(18f * s);
            GUILayout.Label("Все " + totalBones + " костей очищены и внесены в атлас.", summaryBodyStyle);
            GUILayout.Label("Основное прохождение: " + mainBones + " костей.", summaryBodyStyle);
            GUILayout.Label("Средняя чистота за смену: " + Pct(allAverage), summaryBodyStyle);
            GUILayout.Label("Ошибки сверки с атласом: " + allWrongAttempts +
                            "   ·   с замечанием: " + allNotes, summaryBodyStyle);
            GUILayout.Label("ОЦЕНКА: " + Grade(allAverage), summaryAccentStyle);
            GUILayout.Space(18f * s);
            GUILayout.Label("ИТОГОВЫЙ РАЗРЯД", bookSmallStyle);
            GUILayout.Label(FinalRank(allAverage, allWrongAttempts), summaryAccentStyle);
            GUILayout.Space(20f * s);
            GUILayout.Label("Коллекция передана в фонд. Смена закрыта.", summaryBodyStyle);
            GUILayout.FlexibleSpace();
            GUI.backgroundColor = new Color(0.55f, 0.18f, 0.08f);
            if (GUILayout.Button("НАЧАТЬ ЗАНОВО", summaryActionStyle, GUILayout.Height(54f * s)))
                Restart();
            GUI.backgroundColor = Color.white;
        }

        GUILayout.EndArea();
    }

    static void DrawPhotoPlate(Rect rect, Texture2D photo, float border)
    {
        if (photo == null) return;
        float aspect = photo.width / (float)Mathf.Max(1, photo.height);
        float w = rect.width;
        float h = rect.height;
        if (w / h > aspect) w = h * aspect;
        else h = w / aspect;
        var fit = new Rect(rect.x + (rect.width - w) * 0.5f,
                           rect.y + (rect.height - h) * 0.5f, w, h);

        GUI.color = new Color(0.20f, 0.14f, 0.09f, 0.92f);
        GUI.DrawTexture(new Rect(fit.x - border, fit.y - border,
            fit.width + border * 2f, fit.height + border * 2f), Texture2D.whiteTexture);
        GUI.color = new Color(0.93f, 0.88f, 0.77f, 1f);
        GUI.DrawTexture(new Rect(fit.x - 1f, fit.y - 1f,
            fit.width + 2f, fit.height + 2f), Texture2D.whiteTexture);
        GUI.color = new Color(0.97f, 0.94f, 0.87f, 1f);
        GUI.DrawTexture(fit, photo, ScaleMode.StretchToFill);
        GUI.color = Color.white;
    }
}
