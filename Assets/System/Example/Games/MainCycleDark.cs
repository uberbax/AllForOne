using System;
using System.Collections;
using System.Collections.Generic;
using EditorAttributes;
using LayerLab;
using NavMeshPlus.Extensions;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Diagnostics;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public interface IBattleEntranceEffect
{
    void Cover();
    float BeginReveal();
}

public class MainCycleDark : MonoBehaviour
{
    [HelpBox("Set this", MessageMode.Warning)]  
    public Button oneIteration;
    [HelpBox("Set this", MessageMode.Warning)]  
    public Transform spawnPoint;
    public bool AlwaysMove = true;
    public Button moveSkill;
    private RObj main;
    private RObj secondMain;

    public Camera mainCamera;
    public GameObject otherScene;

    public SampleCharacterMover mover;
    [Header("Other")] 
    [HelpBox("Set this", MessageMode.Warning)]    
    public Button skipTurn;


    [Header("<color=red>MENU</color>")] 
    [HelpBox("Set this", MessageMode.Warning)]
    public Button start;
    [SerializeField] private Button newGameButton;
    [SerializeField] private GameObject storyIntro;
    private bool startMenuAccepted;
    [HelpBox("Set this", MessageMode.Warning)]
    public GameObject loading;
    public List<GameObject> activateAfterLoading;
    
    public GameObject logo;
    public GameObject firstSlide;

    [Header("Lift")] 
    public List<Transform> demonGuis = new List<Transform>();
    [SerializeField] private AudioClip[] demonApproachVoices = Array.Empty<AudioClip>();
    [SerializeField, Min(0)] private float demonGuiDistance = 300f;
    [SerializeField, Min(0)] private float demonGuiDistanceHysteresis = 50f;
    public Button goDownPrison;
    public GameObject cages;
    public GameObject lift;
    [SerializeField] private AudioClip prisonLiftSound;
    public GameObject dynScreen;
    public Transform liftLo;
    public Transform liftHi;
    public Transform dynScreenLo;
    public Transform dynScreenHi;
    public GameObject character;
    public GameObject door;
    
    public Transform charEnd;
    public UiLoopVideo charLift;
    
    [Header("Embark")]
    public Button embark;
    [SerializeField] private Sprite embarkWarningIcon;
    public GameObject map;
    [SerializeField] private Slider missionMapExperience;
    [SerializeField] private TMP_Text missionMapLevel;
    [SerializeField] private TMP_Text missionMapExperienceText;
    [SerializeField] private TMP_Text missionMapSkillRunes;
    public GameObject prev;
    
    [Header("Town Back")]
    public Button townBack;

    [Header("Map Markers")]
    public List<Button> missions = new List<Button>();
    public GameObject infoBattle;
    public Button goBattle;
    public GameObject backs;
    public GameObject heroes;
    public GameObject battleUI;
    
    public GameObject managment;
    
    public void HandleLift()
    {
        if (prisonVisitActive) return;
        CapturePrisonState();
        prisonVisitActive = true;
        int visit = ++prisonVisit;
        canMovePrison = false;
        prisonScrollInitialized = false;
        UpdatePrisonControls();
        StopPrisonMovement();
        Transitioner.instance.DoFade(1, 1, () =>
        {
            if (prisonVisitActive && visit == prisonVisit) cages.SetActive(true);
        }, () =>
        {
            if (!prisonVisitActive || visit != prisonVisit) return;
            PlayPrisonLiftSound();
            UtilsControl.Instance.MoveTo(lift.transform, 200f, liftLo.position, () =>
            {
                if (!prisonVisitActive || visit != prisonVisit) return;
                UtilsControl.Instance.MoveTo(dynScreen.transform, 200f, dynScreenLo.position, () =>
                {
                    if (!prisonVisitActive || visit != prisonVisit) return;
                    if (prisonLiftSource != null) prisonLiftSource.Stop();
                    //particles dust ?
                    door.GetComponent<SpriterAnim>().CrossFade("open", 0);
                    //enable movement
                    
                    //we move char
                    charLift.transform.parent = lift.transform.parent; 
                    //lift.transform.parent = lift.transform.parent.parent;
                    
                    prisonExitRoutine = StartCoroutine(WalkFromPrisonLift(visit));
                    
                }, null, useRight:false);
            }, null, useRight:false);
        });
    }

    public bool canMovePrison = false;
    public GameObject buttonNext;
    public GameObject buttonPrev;
    [SerializeField] private GameObject prisonReturnToTown;
    [SerializeField] private GameObject prisonFeedWarning;
    
    [SerializeField, Min(0)] private float prisonMoveSpeed = 200f;
    [SerializeField] private bool prisonVideoFacesLeft = true;

    private PrisonMoveArrow prisonNextArrow;
    private PrisonMoveArrow prisonPrevArrow;
    private bool prisonWalking;
    private bool prisonScrollInitialized;
    private Vector3 prisonBackgroundHome;
    private Vector3 prisonLiftHome;
    private float prisonScrollOffset;
    private float prisonMaxScroll;
    private readonly Vector3[] prisonContentCorners = new Vector3[4];

    private PrisonTransformState[] prisonInitialState;
    private int prisonVisit;
    private bool prisonVisitActive;
    private Coroutine prisonExitRoutine;
    private string prisonDoorState;
    private AudioSource prisonLiftSource;

    private void PlayPrisonLiftSound()
    {
        if (prisonLiftSound == null) return;

        float volume = 1f;
        if (MainStates.instance != null && MainStates.instance.all.TryGetValue("settings", out var settings))
            volume = Mathf.Clamp01(settings.GetPar("volume_sound"));
        if (volume <= 0f) return;

        if (prisonLiftSource == null)
        {
            prisonLiftSource = lift.AddComponent<AudioSource>();
            prisonLiftSource.playOnAwake = false;
            prisonLiftSource.spatialBlend = 0f;
        }

        prisonLiftSource.clip = prisonLiftSound;
        prisonLiftSource.volume = volume;
        prisonLiftSource.Play();
    }

    private void CapturePrisonState()
    {
        prisonInitialState = new[]
        {
            new PrisonTransformState(dynScreen.transform),
            new PrisonTransformState(lift.transform),
            new PrisonTransformState(charLift.transform)
        };
        var animation = door != null ? door.GetComponent<SpriterAnim>() : null;
        prisonDoorState = animation != null
            ? string.IsNullOrEmpty(animation.curAnim) ? animation.defaultAnim : animation.curAnim
            : null;
    }

    public void RestorePrisonState()
    {
        prisonVisit++;
        prisonVisitActive = false;
        if (prisonLiftSource != null) prisonLiftSource.Stop();
        if (prisonFeedWarning != null) prisonFeedWarning.SetActive(false);
        canMovePrison = false;
        UpdateDemonGuis();
        UpdatePrisonControls();
        StopPrisonMovement();
        if (prisonExitRoutine != null)
        {
            StopCoroutine(prisonExitRoutine);
            prisonExitRoutine = null;
        }

        prisonScrollInitialized = false;
        prisonScrollOffset = 0;
        prisonMaxScroll = 0;
        if (prisonInitialState == null) return;

        foreach (var state in prisonInitialState)
        {
            if (state.Target == null) continue;
            var move = state.Target.GetComponent<MoveDir>();
            if (move != null && move.cr != null)
            {
                if (UtilsControl.Instance != null) UtilsControl.Instance.StopCoroutine(move.cr);
                move.cr = null;
            }

            state.Target.SetParent(state.Parent, false);
        }

        foreach (var state in prisonInitialState) state.Restore();
        Array.Sort(prisonInitialState, (a, b) => a.SiblingIndex.CompareTo(b.SiblingIndex));
        foreach (var state in prisonInitialState)
            if (state.Target != null) state.Target.SetSiblingIndex(state.SiblingIndex);
        prisonInitialState = null;

        var animation = door != null ? door.GetComponent<SpriterAnim>() : null;
        if (animation != null && !string.IsNullOrEmpty(prisonDoorState))
            animation.CrossFade(prisonDoorState, 0);
        if (charLift != null) charLift.Play("idle");
    }

    private sealed class PrisonTransformState
    {
        public Transform Target { get; }
        public Transform Parent { get; }
        public int SiblingIndex { get; }

        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private readonly Vector3 scale;
        private readonly Vector2 anchorMin, anchorMax, pivot, sizeDelta;
        private readonly Vector3 anchoredPosition;
        private readonly string name;
        private readonly bool active;

        public PrisonTransformState(Transform target)
        {
            Target = target;
            Parent = target.parent;
            SiblingIndex = target.GetSiblingIndex();
            position = target.localPosition;
            rotation = target.localRotation;
            scale = target.localScale;
            name = target.name;
            active = target.gameObject.activeSelf;
            if (target is RectTransform rect)
            {
                anchorMin = rect.anchorMin;
                anchorMax = rect.anchorMax;
                pivot = rect.pivot;
                sizeDelta = rect.sizeDelta;
                anchoredPosition = rect.anchoredPosition3D;
            }
        }

        public void Restore()
        {
            if (Target == null) return;
            Target.name = name;
            if (Target is RectTransform rect)
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.pivot = pivot;
                rect.sizeDelta = sizeDelta;
                rect.anchoredPosition3D = anchoredPosition;
            }
            else Target.localPosition = position;
            Target.localRotation = rotation;
            Target.localScale = scale;
            var move = Target.GetComponent<MoveDir>();
            if (move != null)
            {
                move.where = Target.position;
                move.dir = Vector3.zero;
            }
            Target.gameObject.SetActive(active);
        }
    }


    private void UpdatePrisonControls()
    {
        if (buttonNext != null && buttonNext.activeSelf != canMovePrison)
            buttonNext.SetActive(canMovePrison);
        if (buttonPrev != null && buttonPrev.activeSelf != canMovePrison)
            buttonPrev.SetActive(canMovePrison);
        if (prisonReturnToTown != null && prisonReturnToTown.activeSelf != canMovePrison)
            prisonReturnToTown.SetActive(canMovePrison);
    }

    private void HandlePrisonMovement()
    {
        UpdatePrisonControls();
        if (!canMovePrison || charLift == null || cages == null ||
            !cages.activeInHierarchy || !charLift.isActiveAndEnabled)
        {
            SetPrisonWalking(false);
            return;
        }

        if (prisonFeedWarning != null && prisonFeedWarning.activeInHierarchy)
        {
            StopPrisonMovement();
            return;
        }

        bool moveRight = (prisonNextArrow != null && prisonNextArrow.IsHeld) ||
                         Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ||
                         Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool moveLeft = (prisonPrevArrow != null && prisonPrevArrow.IsHeld) ||
                        Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ||
                        Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        int direction = (moveRight ? 1 : 0) - (moveLeft ? 1 : 0);
        var area = cages.transform as RectTransform;
        var characterRect = charLift.transform as RectTransform;
        if (direction == 0 || area == null || characterRect == null)
        {
            SetPrisonWalking(false);
            return;
        }

        if (!prisonScrollInitialized) InitializePrisonScroll(area);
        var position = area.InverseTransformPoint(characterRect.position);
        float worldX = position.x + prisonScrollOffset;
        float halfWidth = Mathf.Abs(area.InverseTransformVector(
            characterRect.TransformVector(Vector3.right * characterRect.rect.width)).x) * .5f;
        float margin = Mathf.Min(halfWidth, area.rect.width * .5f);
        float nextX = Mathf.Clamp(worldX + direction * prisonMoveSpeed * Time.unscaledDeltaTime,
            area.rect.xMin + margin, area.rect.xMax - margin + prisonMaxScroll);
        bool moving = !Mathf.Approximately(nextX, worldX);
        SetPrisonWalking(moving);
        if (moving)
        {
            FacePrisonDirection(direction);
            if (!charLift.IsAnimationVisible("walk")) return;
            ApplyPrisonScroll(area, characterRect, nextX);
            footstepsMovementFrame = Time.frameCount;
        }
    }

    private void InitializePrisonScroll(RectTransform area)
    {
        prisonScrollOffset = 0;
        prisonMaxScroll = 0;
        if (dynScreen != null)
        {
            prisonBackgroundHome = area.InverseTransformPoint(dynScreen.transform.position);
            var content = dynScreen.transform.Find("total") as RectTransform;
            if (content != null)
            {
                content.GetWorldCorners(prisonContentCorners);
                float rightEdge = area.rect.xMax;
                foreach (var corner in prisonContentCorners)
                    rightEdge = Mathf.Max(rightEdge, area.InverseTransformPoint(corner).x);
                prisonMaxScroll = Mathf.Max(0, rightEdge - area.rect.xMax);
            }
        }

        if (lift != null)
        {
            if (lift.transform.parent != area) lift.transform.SetParent(area, true);
            prisonLiftHome = area.InverseTransformPoint(lift.transform.position);
        }

        prisonScrollInitialized = true;
    }

    private void ApplyPrisonScroll(RectTransform area, RectTransform actor, float worldX)
    {
        prisonScrollOffset = Mathf.Clamp(worldX - area.rect.center.x, 0, prisonMaxScroll);
        if (dynScreen != null)
            dynScreen.transform.position = area.TransformPoint(prisonBackgroundHome - Vector3.right * prisonScrollOffset);
        //if (lift != null) lift.transform.position = area.TransformPoint(prisonLiftHome);

        var position = area.InverseTransformPoint(actor.position);
        position.x = worldX - prisonScrollOffset;
        actor.position = area.TransformPoint(position);
    }

    private IEnumerator WalkFromPrisonLift(int visit)
    {
        var direction = cages.transform.InverseTransformPoint(charEnd.position).x -
                        cages.transform.InverseTransformPoint(charLift.transform.position).x;
        FacePrisonDirection(direction);
        charLift.Play("walk");
        while (!charLift.IsAnimationVisible("walk"))
        {
            if (!prisonVisitActive || visit != prisonVisit ||
                !cages.activeInHierarchy || !charLift.isActiveAndEnabled) yield break;
            yield return null;
        }

        if (!prisonVisitActive || visit != prisonVisit) yield break;
        UtilsControl.Instance.MoveTo(charLift.transform, 200, charEnd.position, () =>
        {
            if (!prisonVisitActive || visit != prisonVisit) return;
            charLift.Play("idle");
            InitializePrisonScroll((RectTransform)cages.transform);
            canMovePrison = true;
            lift.transform.parent = dynScreen.transform;
            UpdatePrisonControls();
            if (DarkQuestList.Complete(DarkQuestList.Prison)) MainStates.instance.Save();
        }, null, useRight:false, eachF: _ =>
        {
            if (prisonVisitActive && visit == prisonVisit && charLift.isActiveAndEnabled && Time.deltaTime > 0f)
                footstepsMovementFrame = Time.frameCount;
        }, ignoreFlip:true);
    }

    public List<GameObject> actives;
    public AudioClip musicMain;

    [SerializeField] private AudioClip footstepsClip;
    [SerializeField] private AudioClip attackFootstepsClip;
    [SerializeField, Range(0f, 1f)] private float footstepsVolume = .55f;
    private AudioSource footstepsSource;
    private int footstepsMovementFrame = -1;

    private AudioSource attackFootstepsSource;
    private RObj attackFootstepsUnit;
    private int attackFootstepsFrame = -1;

    private void TrackNaprigFootsteps(RObj actor, float duration)
    {
        if (battleUI == null || !battleUI.activeInHierarchy || attackFootstepsClip == null ||
            actor.dbID == "cultist_boss" || duration <= 0f) return;

        attackFootstepsFrame = Time.frameCount;
        if (ReferenceEquals(attackFootstepsUnit, actor)) return;

        if (attackFootstepsSource == null)
        {
            attackFootstepsSource = gameObject.AddComponent<AudioSource>();
            attackFootstepsSource.playOnAwake = false;
            attackFootstepsSource.spatialBlend = 0f;
        }

        attackFootstepsUnit = actor;
        attackFootstepsSource.clip = attackFootstepsClip;
        attackFootstepsSource.volume = GetFootstepVolume();
        attackFootstepsSource.pitch = Mathf.Clamp(attackFootstepsClip.length * Time.timeScale / duration, .65f, 3f);
        attackFootstepsSource.Play();
    }

    private void StopAttackFootsteps()
    {
        if (attackFootstepsUnit == null) return;
        attackFootstepsUnit = null;
        attackFootstepsFrame = -1;
        if (attackFootstepsSource != null) attackFootstepsSource.Stop();
    }

    private void UpdateFootsteps()
    {
        if (attackFootstepsFrame != Time.frameCount) StopAttackFootsteps();
        if (footstepsMovementFrame != Time.frameCount || footstepsClip == null)
        {
            if (footstepsSource != null && footstepsSource.isPlaying) footstepsSource.Stop();
            return;
        }

        if (footstepsSource == null)
        {
            footstepsSource = gameObject.AddComponent<AudioSource>();
            footstepsSource.playOnAwake = false;
            footstepsSource.loop = true;
            footstepsSource.spatialBlend = 0f;
            footstepsSource.clip = footstepsClip;
        }

        footstepsSource.volume = GetFootstepVolume();
        if (!footstepsSource.isPlaying) footstepsSource.Play();
    }

    private float GetFootstepVolume()
    {
        float volume = 1f;
        if (MainStates.instance != null && MainStates.instance.all.TryGetValue("settings", out var settings))
            volume = settings.GetPar("volume_sound");
        return Mathf.Clamp01(footstepsVolume * volume);
    }
    public void MusicCheck()
    {
        bool q = false;
        foreach (var a in actives) if (a.activeInHierarchy) q = true;
        if (!q && musicMain != SoundManager.instance.source.clip)
        {
            SoundManager.instance.source.clip = musicMain;
            SoundManager.instance.source.Play();
        }
    }
    
    private void LateUpdate()
    {
        UpdateDemonGuis();
        UpdateBattleWorldInteractions();
        UpdateInventoryDragHighlight();
        UpdateMissionMapProgress();
        UpdateBattleHeroBars();
        MusicCheck();
        UpdateFootsteps();
        if (!battleFootstepFog) ClearBattleFogWake();
        //if (canMovePrison && prisonScrollInitialized && cages != null && lift != null)
        //    lift.transform.position = cages.transform.TransformPoint(prisonLiftHome);
    }

    private void UpdateDemonGuis()
    {
        if (demonGuis == null) return;
        bool canShow = canMovePrison && cages != null && cages.activeInHierarchy &&
                       charLift != null && charLift.isActiveAndEnabled;
        var area = cages != null ? cages.transform : null;
        float characterX = canShow ? area.InverseTransformPoint(charLift.transform.position).x : 0;
        float distance = Mathf.Max(0, demonGuiDistance);
        float hysteresis = Mathf.Max(0, demonGuiDistanceHysteresis);
        for (int i = 0; i < demonGuis.Count; i++)
        {
            var gui = demonGuis[i];
            if (gui == null) continue;
            bool visible = canShow && Mathf.Abs(area.InverseTransformPoint(gui.position).x - characterX) <=
                distance + (gui.gameObject.activeSelf ? hysteresis : 0);
            if (gui.gameObject.activeSelf == visible) continue;

            gui.gameObject.SetActive(visible);
            if (visible && i < demonApproachVoices.Length)
                SoundManager.instance?.PlayEffect(demonApproachVoices[i]);
        }
    }

    private void FacePrisonDirection(float direction)
    {
        if (Mathf.Approximately(direction, 0)) return;
        var characterTransform = charLift.transform;
        var parent = characterTransform.parent;
        var right = cages.transform.TransformVector(Vector3.right);
        float parentDirection = parent != null ? parent.InverseTransformVector(right).x : right.x;
        var scale = characterTransform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction * parentDirection) *
                  (prisonVideoFacesLeft ? -1 : 1);
        characterTransform.localScale = scale;
    }

    private void SetPrisonWalking(bool walking)
    {
        if (prisonWalking == walking) return;
        prisonWalking = walking;
        if (charLift != null) charLift.Play(walking ? "walk" : "idle");
    }

    private void StopPrisonMovement()
    {
        if (prisonNextArrow != null) prisonNextArrow.Release();
        if (prisonPrevArrow != null) prisonPrevArrow.Release();
        SetPrisonWalking(false);
    }

    private void OnDisable()
    {
        if (embarkWarning != null) embarkWarning.SetActive(false);
        if (prisonLiftSource != null) prisonLiftSource.Stop();
        ClearInventoryDragHighlight();
        footstepsMovementFrame = -1;
        if (footstepsSource != null) footstepsSource.Stop();
        StopAttackFootsteps();
        StopPrisonMovement();
        SetBattleWalking(false);
        ClearBattleFogWake();
        if (SkillExecutor.instance != null) SkillExecutor.instance.StageEnemySummon -= TrySummonStageEnemy;
        if (MainStates.instance != null) MainStates.instance.NaprigApproachMoved -= TrackNaprigFootsteps;
        StopStageCombat();
        HideBattleAnnouncement();
        ResetBattleDefeat();
        HideBattleDistanceWarning();
        ResetBattleApproachDialogue();
        ClearStagedCoffins();
        ClearBattleLootPouches();
        StopTrackingBattleLoot();
        RestoreBattleCamera();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            footstepsMovementFrame = -1;
            if (footstepsSource != null) footstepsSource.Stop();
            StopAttackFootsteps();
            StopPrisonMovement();
            SetBattleWalking(false);
        }
    }


    public void ClosePrisonCages()
    {
        RestorePrisonState();
        cages.SetActive(false);
    }

    private void DoMenu()
    {
        start.onClick.RemoveListener(BeginFromMenu);
        start.onClick.AddListener(BeginFromMenu);
        if (newGameButton != null)
        {
            newGameButton.onClick.RemoveListener(BeginFromMenu);
            newGameButton.onClick.AddListener(BeginFromMenu);
        }
    }

    private void BeginFromMenu()
    {
        if (startMenuAccepted) return;
        startMenuAccepted = true;

        if (storyIntro == null)
        {
            Transitioner.instance.Simple(loading, activateAfterLoading);
            return;
        }

        storyIntro.SetActive(true);
        foreach (var view in activateAfterLoading)
            view.SetActive(false);
        loading.SetActive(false);
    }

    public void FinishStoryIntro()
    {
        if (!startMenuAccepted || storyIntro == null || !storyIntro.activeSelf) return;
        Transitioner.instance.Simple(storyIntro, activateAfterLoading);
    }

    private void Awake()
    {
        if (battleMinimapMarker != null && battleMinimapStart != null)
            battleMinimapMarkerOffset = battleMinimapStart.InverseTransformPoint(battleMinimapMarker.position);
        inventoryWindow = managment != null ? managment.transform.Find("INVENTORY") : null;
        inventoryEquipment = inventoryWindow != null ? inventoryWindow.Find("Window/Char")?.GetComponent<UIfiller>() : null;
        if (inventoryWindow != null)
            foreach (var stat in inventoryWindow.GetComponentsInChildren<ViewPar>(true))
                stat.numberFormat = "0";

        var roster = managment != null ? managment.transform.Find("HERO_PANNEL/ScrollbarHeroes/Sliding Area/herolist") : null;
        if (roster != null)
            foreach (var stat in roster.GetComponentsInChildren<UnoAll>(true))
                if (stat.param == "attack" || stat.param == "max_health")
                    stat.NumberFormat = "0";
        RegisterBattleWorldButtons(heroes);
        foreach (var background in battleBgs) RegisterBattleWorldButtons(background);
        if (battleLootChest != null) battleLootChest.gameObject.SetActive(false);
        UpdatePrisonControls();
        if (buttonNext != null)
            prisonNextArrow = buttonNext.GetComponent<PrisonMoveArrow>() ?? buttonNext.AddComponent<PrisonMoveArrow>();
        if (buttonPrev != null)
            prisonPrevArrow = buttonPrev.GetComponent<PrisonMoveArrow>() ?? buttonPrev.AddComponent<PrisonMoveArrow>();
        EventManager.SUB("PARSE_ENDED", B);

        //give one building at start

        EventManager.SUB("game_start", (x) => StartGame());

        oneIteration.onClick.AddListener(() => StartCoroutine(MainStates.instance.OneIteration(true)));

        EventManager.SUB("main_move", (x) => { PositionSetter.instance.OpenFog(x.pos); });

        EventManager.SUB("battle_start", (x) =>
        {
            MainStates.instance.inBattle = true;
            MainStates.instance.InIteration = false;
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
                coroutine = null;
            }
        });
        EventManager.SUB("battle_press", BattleClicked);

        EventManager.SUB("after_battle", (x) =>
        {
            if (DungeonController.instance.inDungeon)
                return;
            
            MainStates.manualDt = false;
            BattleController.instance.Clean();
            ModelStatistics.instance.SetStatValueForce("battle", 1);
            MainStates.lastBattleTime = Time.time;
            //mainCamera.GetComponent<CameraFollow>().target = main.main.transform;
            secondMain.Destroy();
            MainStates.instance.UI_skills.SetActive(false);
            MainStates.instance.UI_unitsPlaced.SetActive(false);
            if (MainStates.instance.lastBattleResult == 0)
            {
                //update kill chests
                foreach (var v in MainStates.instance.chests)
                {
                    if (v == null) continue;
                    var rr = MainStates.instance.GetDistance(
                        MainStates.instance.lastBattleTrigger.GetComponent<ObjHolder>().obj, v, out float ff);
                    if (rr < 5)
                    {
                        v.ChangePar("kill", 1);
                    }
                }
                Destroy(MainStates.instance.lastBattleTrigger);
                MainStates.instance.inBattle = false;
            }
            else
            {
                MainStates.instance.inBattle = false;
            }
            ActivateOtherScene(false);
            
            //raid_boss ?
            MainStates.instance.curObjs["last_boss"] = null;
            MainStates.instance.dropTables["battle_reward"] = new List<Bon>();
        });

        EventManager.SUB("battle_leave", (x) =>
        {
            DungeonController.instance.inDungeon = false;
            MainStates.manualDt = false;
            BattleController.instance.Flee();
            BattleController.instance.Clean();
            ModelStatistics.instance.SetStatValueForce("battle", 1);
            //mainCamera.GetComponent<CameraFollow>().target = main.main.transform;
            secondMain.Destroy();
            MainStates.instance.UI_skills.SetActive(false);
            //MainStates.instance.UI_unitsPlaced.SetActive(false);
            {
                MainStates.instance.inBattle = false;
            }
            ActivateOtherScene(false);
            MainStates.instance.curObjs["last_boss"] = null;
            MainStates.instance.dropTables["battle_reward"] = new List<Bon>();
        });

        //EventManager.SUB("go_home", (x) => { Camera.main.GetComponent<CameraFollow>().target = basePos; });

        //EventManager.SUB("go_map", (x) => { Camera.main.GetComponent<CameraFollow>().target = main.main.transform; });

        EventManager.SUB("battle_ended", BattleEnded);
        
        EventManager.SUB("potion_used", (x) =>
        {
            MainStates.instance.awaitUnits["second_main"] = 0;
        });

        skipTurn.onClick.AddListener(() => SkipTurn());
        MainStates.handleCDInNoBattle = false;
        
        goDownPrison.onClick.AddListener(HandleLift);
        embark.onClick.AddListener(HandleEmbark);
        townBack.onClick.AddListener(HandleBack);
        
        HandleMarkers();
    }

    public void HandleMarkers()
    {
        var title = infoBattle.transform.Find("Image/head")?.GetComponent<TMP_Text>();
        var description = infoBattle.transform.Find("Image/Description")?.GetComponent<TMP_Text>();
        var defaultTitle = title != null ? title.text : null;
        var defaultDescription = description != null ? description.text : null;
        foreach (var marker in missions)
        {
            if (marker == null) continue;
            var markerName = marker.transform.parent.name;
            // Keep the original prefab instance names working in saved versions of Game_Dark1.
            bool returnsToTown = markerName == "mark_town" || markerName == "markitem (3)";
            if (returnsToTown || markerName == "mark_quest1" || markerName == "mark_quest2" ||
                markerName == "mark_quest3" || markerName == "mark_quest4" || markerName == "mark_quest5" ||
                markerName == "markitem (2)" ||
                markerName == "markitem (6)" || markerName == "markitem (7)")
            {
                if (marker.targetGraphic != null) marker.targetGraphic.raycastTarget = true;
            }

            if (returnsToTown) marker.onClick.AddListener(HandleBack);
            else marker.onClick.AddListener(() =>
            {
                selectedBattleLocation = markerName switch
                {
                    "mark_quest1" => "autumn",
                    "mark_quest2" => "marsh",
                    "mark_quest3" => "winter",
                    "mark_quest4" => "cathedral",
                    "mark_quest5" => "graveyard",
                    _ => null
                };
                var region = FindBattleLocation(selectedBattleLocation);
                if (title != null) title.text = string.IsNullOrEmpty(region?.title) ? defaultTitle : region.title;
                if (description != null) description.text = string.IsNullOrEmpty(region?.description) ? defaultDescription : region.description;
                infoBattle.SetActive(true);
            });
        }
        
        List<GameObject> toDeactiv = new List<GameObject>();
        toDeactiv.Add(managment);
        toDeactiv.AddRange(deactivateBattle);

        goBattle.onClick.AddListener(() =>
        {
            if (battleEntryInProgress) return;

            string location = selectedBattleLocation;
            SelectBattleBackground(location);
            var battleObjects = new List<GameObject> { backs, heroes };
            battleObjects.AddRange(battleBgs);
            battleObjects.Add(battleUI);
            battleEntryInProgress = true;
            Transitioner.instance.Simple(map, battleObjects,
                end: () => battleEntryInProgress = false,
                toDeactivate: toDeactiv,
                prepare: () => SpawnInventoryHeroes(location));
        });
    }

    private bool battleEntryInProgress;
    private string selectedBattleLocation;

    [Serializable]
    private sealed class BattleLocation
    {
        public string id;
        [Tooltip("Editable scene background. When assigned, its own layers replace the legacy sprite overrides below.")]
        public GameObject backgroundRoot;
        public GameObject finaleMarker;
        public Sprite sky;
        public Sprite distant;
        public Sprite distantContinue;
        public Sprite near;
        public Sprite nearContinue;
        public Sprite path;
        public Sprite ledge;
        public Sprite soil;
        public Sprite[] clouds;
        public string title;
        [TextArea] public string description;
        public GameObject[] scenery;
        public SpriteRenderer[] hiddenSprites;
    }

    [SerializeField] private BattleLocation[] battleLocations = Array.Empty<BattleLocation>();
    private readonly Dictionary<SpriteRenderer, (Sprite Sprite, bool Enabled)> battleLocationOriginalSprites = new();
    private readonly List<GameObject> battleLocationActivatedLayers = new();

    private BattleLocation FindBattleLocation(string id) =>
        id == null ? null : Array.Find(battleLocations, entry => entry != null && entry.id == id);

    private void SelectBattleBackground(string id)
    {
        // Select while the shared parent is still hidden. Only this location starts its effects.
        var selected = FindBattleLocation(id)?.backgroundRoot;
        if (!selected) selected = FindBattleLocation("graveyard")?.backgroundRoot;
        foreach (var location in battleLocations)
        {
            var root = location?.backgroundRoot;
            if (root) root.SetActive(root == selected);
        }
    }

    private void ApplyBattleLocation(string id)
    {
        // Graveyard uses the original background and props from the scene.
        if (id == null || id == "graveyard") return;
        var location = FindBattleLocation(id);
        if (location == null)
        {
            Debug.LogWarning($"Battle location '{id}' has no background assigned.", this);
            return;
        }

        if (location.hiddenSprites != null)
            foreach (var item in location.hiddenSprites)
                if (item != null) SwapBattleLayer(item.transform, null);
        if (location.backgroundRoot) return;

        // Compatibility for scenes still using the original shared background.
        if (location.scenery != null)
            foreach (var item in location.scenery)
            {
                if (item == null || item.activeSelf) continue;
                battleLocationActivatedLayers.Add(item);
                item.SetActive(true);
            }
        foreach (var background in battleBgs)
        {
            if (background == null) continue;
            bool continuation = background.name == "BACKGROUND-BATTLE_CONTINUE";
            if (!continuation && background.name != "BACKGROUND-BATTLE") continue;

            var root = background.transform;
            // Keep the scene's parallax targets and interaction children in place.
            SwapBattleLayer(root.Find("BG Layer 01"), location.sky, activate: true);
            SwapBattleLayer(root.Find("BG Layer 02"), continuation ? location.distantContinue : location.distant);
            SwapBattleLayer(root.Find("BG Layer 03"), continuation ? location.nearContinue : location.near);
            SwapBattleLayer(root.Find("BG Layer 04"), location.path);
            SwapBattleLayer(root.Find("BG Layer 05"), location.ledge);
            SwapBattleLayer(root.Find("BG Layer 06"), location.soil);

            var cloudRoot = root.Find("BG Layer 01 Atlas");
            if (cloudRoot == null) continue;
            foreach (Transform cloud in cloudRoot)
            {
                int index = cloud.name switch
                {
                    "Cloud 03" => 0,
                    "Cloud 04" => 1,
                    "Cloud 05" => 2,
                    "Cloud 07" => 3,
                    _ => -1
                };
                SwapBattleLayer(cloud, index >= 0 && location.clouds != null && index < location.clouds.Length
                    ? location.clouds[index] : null);
            }
        }
    }

    private void SwapBattleLayer(Transform layer, Sprite sprite, bool activate = false)
    {
        if (layer == null || !layer.TryGetComponent<SpriteRenderer>(out var renderer)) return;
        battleLocationOriginalSprites.Add(renderer, (renderer.sprite, renderer.enabled));
        if (sprite != null) renderer.sprite = sprite;
        renderer.enabled = sprite != null;
        if (activate && sprite != null && !layer.gameObject.activeSelf)
        {
            battleLocationActivatedLayers.Add(layer.gameObject);
            layer.gameObject.SetActive(true);
        }
    }

    private void RestoreBattleLocation()
    {
        foreach (var layer in battleLocationOriginalSprites)
        {
            if (layer.Key == null) continue;
            layer.Key.sprite = layer.Value.Sprite;
            layer.Key.enabled = layer.Value.Enabled;
        }
        battleLocationOriginalSprites.Clear();

        foreach (var layer in battleLocationActivatedLayers)
            if (layer != null) layer.SetActive(false);
        battleLocationActivatedLayers.Clear();
    }
    private readonly List<GameObject> battleInventoryHeroes = new List<GameObject>();
    private readonly List<RObj> battleGroundLoot = new List<RObj>();
    [SerializeField] private GameObject battleMinimap;
    [SerializeField] private RectTransform battleMinimapMarker;
    [SerializeField] private RectTransform battleMinimapStart;
    [SerializeField] private RectTransform battleMinimapEncounter;
    [SerializeField] private RectTransform battleMinimapBoss;
    private Vector3 battleMinimapMarkerOffset;
    [SerializeField] private ScrollRect battleItems;
    [SerializeField, Min(0)] private int battleLootSlotLimit;
    [SerializeField] private GameObject[] battleLootExamples = System.Array.Empty<GameObject>();
    private readonly HashSet<RObj> pendingBattleLoot = new HashSet<RObj>();
    private readonly List<RObj> collectedBattleLoot = new List<RObj>();
    private MainStates battleLootState;

    [SerializeField] private BattleEnemyInfo battleEnemyInfo;
    [SerializeField] private GameObject[] battleTabHighlights = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] battleTabInactive = Array.Empty<GameObject>();

    public RObj InspectedBattleEnemy()
    {
        if (MainStates.instance?.inBattle != true) return null;
        var selected = MainStates.instance.lastTargetSelected;
        if (selected?.main != null && battleSpawnedEnemies.Contains(selected.main) &&
            selected.main.activeInHierarchy && selected.GetPar("health") > 0) return selected;
        foreach (var unit in battleSpawnedEnemies)
        {
            if (unit != null && unit.activeInHierarchy && unit.TryGetComponent<ObjHolder>(out var holder) &&
                holder.obj != null && holder.obj.GetPar("health") > 0) return holder.obj;
        }
        return null;
    }

    private void SelectBattleTab(int index)
    {
        if (battleEnemyInfo != null) battleEnemyInfo.gameObject.SetActive(index == 0);
        if (battleMinimap != null) battleMinimap.SetActive(index == 1);
        if (battleItems != null) battleItems.gameObject.SetActive(index == 2);
        for (int i = 0; i < battleTabHighlights.Length; i++)
            if (battleTabHighlights[i] != null) battleTabHighlights[i].SetActive(i == index);
        for (int i = 0; i < battleTabInactive.Length; i++)
            if (battleTabInactive[i] != null) battleTabInactive[i].SetActive(i != index);
    }

    public void ShowBattleEnemy()
    {
        if (battleEnemyInfo != null) SelectBattleTab(0);
    }

    public void ShowBattleMap() => SelectBattleTab(1);

    private void UpdateBattleMinimapMarker(float worldX)
    {
        if (battleMinimapMarker == null || battleMinimapStart == null ||
            battleMinimapEncounter == null || battleMinimapBoss == null) return;

        const float encounterX = 8f;
        const float bossX = 16f;
        bool firstSegment = worldX <= encounterX;
        float progress = firstSegment ? Mathf.InverseLerp(0f, encounterX, worldX) : Mathf.InverseLerp(encounterX, bossX, worldX);
        var from = firstSegment ? battleMinimapStart : battleMinimapEncounter;
        var to = firstSegment ? battleMinimapEncounter : battleMinimapBoss;

        float distanceFromNode = Mathf.Min(progress, 1f - progress);
        float overLine = Mathf.InverseLerp(.2f, .4f, distanceFromNode);
        var offset = battleMinimapMarkerOffset;
        offset.y = Mathf.SmoothStep(offset.y, 19f, overLine);
        battleMinimapMarker.position = Vector3.Lerp(from.position, to.position, progress) + battleMinimapStart.TransformVector(offset);
    }

    public void ShowBattleItems()
    {
        if (battleItems == null || battleMinimap == null) return;
        SelectBattleTab(2);
        RefreshBattleItems();
    }

    private void BeginBattleLootTracking(MainStates state)
    {
        StopTrackingBattleLoot();
        collectedBattleLoot.Clear();
        ShowBattleMap();
        if (battleItems != null)
        {
            battleItems.StopMovement();
            battleItems.content.anchoredPosition = Vector2.zero;
        }
        battleLootState = state;
        battleLootState.ItemReceived += TrackBattleItem;
    }

    private void StopTrackingBattleLoot()
    {
        if (battleLootState != null) battleLootState.ItemReceived -= TrackBattleItem;
        battleLootState = null;
        pendingBattleLoot.Clear();
    }

    private void TrackBattleItem(RObj recipient, RObj item, float amount)
    {
        if (battleItems == null || recipient != battleLootState.mainPlayer || !pendingBattleLoot.Remove(item)) return;
        var entry = item.GetPar("max_stack") > 1f
            ? collectedBattleLoot.Find(o => o.dbObj == item.dbObj && o.shardID == item.shardID &&
                                           o.GetPar("rarity") == item.GetPar("rarity"))
            : null;
        if (entry == null)
        {
            entry = new RObj
            {
                RID = item.RID,
                dbID = item.dbID,
                dbObj = item.dbObj,
                it = item.it,
                shardID = item.shardID,
                curPars = new Dictionary<string, float>(item.curPars),
                upgradePars = new Dictionary<string, float>(item.upgradePars)
            };
            collectedBattleLoot.Add(entry);
        }
        else
        {
            amount += entry.GetPar("amount");
        }
        entry.curPars["amount"] = amount;
        entry.upgradePars["amount"] = amount;
        if (battleItems.isActiveAndEnabled) RefreshBattleItems();
    }

    private void RefreshBattleItems()
    {
        var grid = battleItems.content;
        const int columns = 3;
        const int minimumCells = 12;
        int cells = battleLootSlotLimit > 0
            ? battleLootSlotLimit
            : Mathf.Max(minimumCells, (collectedBattleLoot.Count + columns - 1) / columns * columns);
        bool showExamples = Application.isEditor && battleLootState == null && collectedBattleLoot.Count == 0;
        foreach (var example in battleLootExamples)
        {
            if (example != null) example.SetActive(showExamples);
        }
        for (int i = 0; i < cells; i++)
        {
            var cell = i < grid.childCount ? grid.GetChild(i) : Instantiate(grid.GetChild(0), grid);
            cell.gameObject.SetActive(true);
            var holder = cell.GetComponentInChildren<ObjHolder>(true);
            holder.obj = i < collectedBattleLoot.Count ? collectedBattleLoot[i] : null;
            holder.gameObject.SetActive(holder.obj != null);
            if (holder.obj != null) holder.OnEnable();
        }
        for (int i = cells; i < grid.childCount; i++)
            grid.GetChild(i).gameObject.SetActive(false);
    }
    [SerializeField] private Sprite battleLootPouchSprite;
    [SerializeField] private UIfiller battleLootChest;
    private GameObject BattleChest => battleLootChest != null ? battleLootChest.gameObject : MainStates.instance?.UI_second;
    private int originalChestSiblingIndex = -1;

    [SerializeField] private Transform battleEncounterTrigger;
    private readonly List<(float X, int Order, string[] EnemyIds)> battleEncounters = new();
    private int nextBattleEncounter;
    private int wonBattleEncounters;
    [SerializeField] private GameObject battleFinaleMarker;
    [SerializeField] private GameObject battleFinalePopup;

    private bool CanOpenBattleFinale => battleEncounters.Count > 0 &&
        wonBattleEncounters == battleEncounters.Count && !BattleEncounterInProgress;

    public void ShowBattleFinale()
    {
        if (battleFinalePopup == null || battleEntryInProgress || !battleUI.activeInHierarchy || !CanOpenBattleFinale) return;
        SetBattleWalking(false);
        battleFinalePopup.transform.SetAsLastSibling();
        battleFinalePopup.SetActive(true);
    }
    private float battlePartyStartFrontX;
    private Coroutine battleEnemyEntrance;

    [SerializeField, Min(0)] private float battleMoveSpeed = 2.5f;
    [SerializeField, Min(0)] private float battleBacktrackDistance = 1.4f;
    [SerializeField] private bool battleVideoFacesLeft = true;
    [SerializeField, Tooltip("Make ground fog curl around the heroes' feet as they walk in battle.")]
    private bool battleFootstepFog = true;
    private ParticleSystem battleFogWake;
    private bool battleFogWakeSourceChecked;
    private readonly List<BattleHeroMovement> battleMovingHeroes = new List<BattleHeroMovement>();
    private bool battleWalking;
    private Camera battleMovementCamera;
    private float battleCameraHomeX;
    private bool battleCameraMoved;
    public float BattleTravelX { get; private set; }
    [SerializeField, Min(0f)] private float ravenScareDistance = .85f;
    private RavenNpc[] battleRavens = Array.Empty<RavenNpc>();
    private const float BattleWarningX = 16f;
    private const float BattleWarningLead = 1f;
    private const string BattleWarningLine = "That's not gonna end well.";
    private CanvasGroup battleApproachDialogue;
    private TMP_Text battleApproachDialogueText;
    private string ravenDialogueLine;
    private bool battleWarningShown;
    private bool BattleApproachDialogueVisible => battleApproachDialogue != null &&
        battleApproachDialogue.gameObject.activeInHierarchy && battleApproachDialogue.alpha > 0f;
    private Coroutine battleApproachDialogueRoutine;
    private bool ravenDialogueShown;
    [SerializeField] private AudioClip ravenTakeoffSound;
    private bool ravenTakeoffSoundPlayed;
    private Action ravenTakeoffCallback;

    private sealed class BattleHeroMovement
    {
        public RObj Hero;
        public RObj InventoryHero;
        public bool Participated;
        public UiLoopVideo Video;
        public bool HasWalk;
        public Transform Feet;
        public float FogStepRemaining;
        public bool FogStepAlternate;
    }

    private void HandleBattleMovement()
    {
        if (battleEntryInProgress) return;

        int direction = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                        (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        MoveBattleHeroes(direction, Time.unscaledDeltaTime);
    }

    private void MoveBattleHeroes(int direction, float deltaTime)
    {
        if (heroes == null || !heroes.activeInHierarchy || battleUI == null || !battleUI.activeInHierarchy)
        {
            SetBattleWalking(false);
            RestoreBattleCamera();
            return;
        }
        if (BattleApproachDialogueVisible ||
            BattleEncounterInProgress || battleDefeatPending ||
            (battleFinalePopup != null && battleFinalePopup.activeInHierarchy))
        {
            SetBattleWalking(false);
            return;
        }
        if (direction == 0 || battleMoveSpeed <= 0 || battleMovingHeroes.Count == 0)
        {
            SetBattleWalking(false);
            return;
        }

        if (battleMovementCamera == null || !battleMovementCamera.isActiveAndEnabled)
            battleMovementCamera = Camera.main;
        float delta = direction * battleMoveSpeed * deltaTime;
        if (direction < 0) delta = Mathf.Max(delta, GetBattleBacktrackDelta());
        if (battleMovementCamera == null) { SetBattleWalking(false); return; }
        if (Mathf.Approximately(delta, 0)) { SetBattleWalking(false); return; }

        SetBattleWalking(true);
        bool ready = true;
        float partyFront = float.NegativeInfinity;
        foreach (var member in battleMovingHeroes)
        {
            if (member.Hero.main == null || !member.Hero.main.activeInHierarchy || member.Hero.GetPar("health") <= 0) continue;
            partyFront = Mathf.Max(partyFront, member.Hero.main.transform.position.x);
            if (member.Video != null)
            {
                var scale = member.Video.transform.localScale;
                scale.x = Mathf.Abs(scale.x) * direction * (battleVideoFacesLeft ? -1 : 1);
                member.Video.transform.localScale = scale;
                if (member.HasWalk && !member.Video.IsAnimationVisible("walk")) ready = false;
            }
            else member.Hero.SetScale(direction > 0);
        }
        // Wait for the decoded walk frame so the party never slides in an idle pose.
        if (!ready || float.IsNegativeInfinity(partyFront)) return;

        bool crossedEncounter = false;
        if (direction > 0 && nextBattleEncounter < battleEncounters.Count)
        {
            float distance = Mathf.Max(0f, battleEncounters[nextBattleEncounter].X - partyFront);
            crossedEncounter = delta >= distance;
            if (crossedEncounter) delta = distance;
        }

        float warningDistance = Mathf.Max(0f, BattleWarningX - BattleWarningLead - partyFront);
        bool crossedWarning = direction > 0 && !battleWarningShown && battleApproachDialogueText != null &&
            partyFront <= BattleWarningX && delta >= warningDistance;
        if (crossedWarning)
        {
            delta = warningDistance;
            crossedEncounter = false;
        }

        if (!battleCameraMoved)
        {
            battleCameraHomeX = battleMovementCamera.transform.position.x;
            battleCameraMoved = true;
        }
        // Hold the camera at the edge of the background while the party closes the gap to the arch.
        float previousCameraTravel = Mathf.Max(BattleTravelX, -battleBacktrackDistance);
        BattleTravelX += delta;
        float cameraTravel = Mathf.Max(BattleTravelX, -battleBacktrackDistance);
        battleMovementCamera.transform.position += Vector3.right * (cameraTravel - previousCameraTravel);
        UpdateBattleMinimapMarker(partyFront + delta);
        if (!Mathf.Approximately(delta, 0f)) footstepsMovementFrame = Time.frameCount;
        foreach (var member in battleMovingHeroes)
        {
            if (member.Hero.main == null || !member.Hero.main.activeInHierarchy || member.Hero.GetPar("health") <= 0) continue;
            var actor = member.Hero.main.transform;
            float previousX = actor.position.x;
            actor.position += Vector3.right * delta;
            member.Hero.Position = actor.position;
            if (battleFootstepFog && delta != 0f) EmitBattleFogStep(member, actor.position, delta);
            if (ravenScareDistance <= 0f) continue;
            foreach (var raven in battleRavens)
                if (raven != null && raven.ScareIfNear(previousX, actor.position.x, ravenScareDistance, ravenTakeoffCallback))
                    ShowRavenDialogue();
        }

        if (crossedWarning && !BattleApproachDialogueVisible)
        {
            battleWarningShown = true;
            ShowBattleApproachDialogue(BattleWarningLine);
        }

        if (crossedEncounter)
        {
            int encounter = nextBattleEncounter++;
            SetBattleWalking(false);
            ClearBattleEnemies();
            SpawnBattleEnemies(encounter, partyFront + delta - battlePartyStartFrontX);
            if (battleSpawnedEnemies.Count > 0)
            {
                SoundManager.instance?.PlayEffect(battleAmbushSound, battleAmbushVolumeScale);
                ShowBattleAnnouncement(battleAmbushBanner, battleAmbushEchoes, hold: 1.25f,
                    onFinished: encounter == 0 ? ShowBattleTutorial : null);
                battleEnemyEntrance = StartCoroutine(PlayBattleEnemyEntrance());
            }
        }
    }

    private void EmitBattleFogStep(BattleHeroMovement member, Vector3 actorPosition, float delta)
    {
        const float stepSpacing = .64f;
        member.FogStepRemaining -= Mathf.Abs(delta);
        if (member.FogStepRemaining > 0f) return;
        member.FogStepRemaining += Mathf.Max(stepSpacing, Mathf.Abs(delta));

        if (!battleFogWakeSourceChecked)
        {
            battleFogWakeSourceChecked = true;
            CreateBattleFogWake();
        }
        if (battleFogWake == null) return;
        if (!battleFogWake.isPlaying) battleFogWake.Play(false);

        var feet = member.Feet != null ? member.Feet.position : actorPosition;
        float direction = Mathf.Sign(delta);
        member.FogStepAlternate = !member.FogStepAlternate;
        feet.x += direction * (member.FogStepAlternate ? .1f : -.1f);
        feet.y += .035f;
        for (int i = 0; i < 3; i++)
        {
            bool trailing = i != 2;
            float drift = direction * (trailing ? -.1f - .28f * i : .28f);
            var puff = new ParticleSystem.EmitParams
            {
                position = feet + new Vector3(drift * .24f, i * .023f, 0f),
                velocity = new Vector3(drift, 0f, 0f),
                startLifetime = 1.05f + .18f * i,
                startSize3D = new Vector3(.84f + .11f * i, .29f + .035f * i, 1f),
                startColor = new Color(.59f, .66f, .70f, trailing ? .34f : .22f),
                rotation = drift * 80f
            };
            battleFogWake.Emit(puff, 1);
        }
    }

    private void CreateBattleFogWake()
    {
        ParticleSystemRenderer source = null;
        foreach (var location in battleLocations)
        {
            var root = location?.backgroundRoot;
            if (!root || !root.activeInHierarchy) continue;
            var fog = root.transform.Find("BACKGROUND-BATTLE/Layer Fog/Ground Fog");
            if (fog) source = fog.GetComponent<ParticleSystemRenderer>();
            break;
        }
        foreach (var background in battleBgs)
        {
            if (source != null && source.sharedMaterial != null) break;
            if (background == null) continue;
            var groundFog = background.transform.Find("Layer Fog/Ground Fog");
            if (groundFog != null && groundFog.TryGetComponent(out source) && source.sharedMaterial != null) break;
            source = null;
        }
        if (source == null) return;

        var wake = new GameObject("Battle Footstep Fog");
        wake.layer = source.gameObject.layer;
        wake.transform.SetParent(heroes.transform, false);
        wake.SetActive(false);
        battleFogWake = wake.AddComponent<ParticleSystem>();
        var main = battleFogWake.main;
        main.playOnAwake = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize3D = true;
        main.maxParticles = 160;

        var emission = battleFogWake.emission;
        emission.enabled = false;
        var shape = battleFogWake.shape;
        shape.enabled = false;
        var lifetime = battleFogWake.velocityOverLifetime;
        lifetime.enabled = true;
        lifetime.space = ParticleSystemSimulationSpace.World;
        var noDrift = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
        lifetime.x = lifetime.z = noDrift;
        lifetime.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, .07f), new Keyframe(.33f, .23f), new Keyframe(.78f, .025f), new Keyframe(1f, -.06f)));
        var spin = battleFogWake.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-.82f, .82f);
        var size = battleFogWake.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, .55f), new Keyframe(.42f, 1f), new Keyframe(1f, 1.55f)));
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .19f),
                new GradientAlphaKey(.53f, .52f), new GradientAlphaKey(0f, 1f) });
        var color = battleFogWake.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        var sheet = battleFogWake.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = sheet.numTilesY = 2;
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, .99f);
        sheet.frameOverTime = 0f;

        var renderer = wake.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + 1;
        wake.SetActive(true);
    }

    private void ClearBattleFogWake()
    {
        if (battleFogWake != null && !battleFogWake.isStopped)
            battleFogWake.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void UseHollowDialogueBorder(Transform border)
    {
        if (border != null && !border.TryGetComponent<UiSolidBorder>(out _))
            border.gameObject.AddComponent<UiSolidBorder>();
    }

    private void PlayRavenTakeoffSound()
    {
        if (ravenTakeoffSoundPlayed) return;
        ravenTakeoffSoundPlayed = true;
        SoundManager.instance?.PlayEffect(ravenTakeoffSound);
    }

    private void ShowRavenDialogue()
    {
        if (ravenDialogueShown || battleApproachDialogue == null) return;

        ravenDialogueShown = true;
        ShowBattleApproachDialogue(ravenDialogueLine);
    }

    private void ShowBattleApproachDialogue(string line)
    {
        if (battleApproachDialogueText != null) battleApproachDialogueText.text = line;
        battleApproachDialogue.alpha = 1f;
        battleApproachDialogue.gameObject.SetActive(true);
        SetBattleWalking(false);
        battleApproachDialogueRoutine = StartCoroutine(FadeBattleApproachDialogue());
    }

    private IEnumerator FadeBattleApproachDialogue()
    {
        yield return new WaitForSecondsRealtime(2f);

        const float fadeDuration = .4f;
        while (battleApproachDialogue != null && battleApproachDialogue.alpha > 0f)
        {
            battleApproachDialogue.alpha = Mathf.MoveTowards(battleApproachDialogue.alpha, 0f, Time.unscaledDeltaTime / fadeDuration);
            yield return null;
        }

        battleApproachDialogueRoutine = null;
    }

    private void ResetBattleApproachDialogue()
    {
        if (battleApproachDialogueRoutine != null) StopCoroutine(battleApproachDialogueRoutine);
        battleApproachDialogueRoutine = null;
        ravenDialogueShown = false;
        battleWarningShown = false;
        if (battleApproachDialogueText != null) battleApproachDialogueText.text = ravenDialogueLine;
        ravenTakeoffSoundPlayed = false;
        if (battleApproachDialogue != null) battleApproachDialogue.alpha = 0f;
    }

    private void RestoreBattleCamera()
    {
        if (battleCameraMoved && battleMovementCamera != null)
        {
            var position = battleMovementCamera.transform.position;
            position.x = battleCameraHomeX;
            battleMovementCamera.transform.position = position;
        }
        if (battleCameraMoved) UpdateBattleMinimapMarker(0f);
        battleCameraMoved = false;
        BattleTravelX = 0f;
    }

    private void SetBattleWalking(bool walking)
    {
        if (battleWalking == walking) return;
        battleWalking = walking;
        foreach (var member in battleMovingHeroes)
        {
            if (member.Video != null)
            {
                if (!walking || member.HasWalk) member.Video.Play(walking ? "walk" : "idle");
            }
            else if (member.Hero.HasVis("animator"))
                member.Hero.visuals["animator"].GetComponent<XDanimator>()?.SetState(walking ? "walk" : "idle");
        }
    }


    private Transform inventoryWindow;
    private UIfiller inventoryEquipment;
    private GameObject previousInventoryDrag;
    private Image inventoryDragHighlight;

    private void ClearInventoryDragHighlight()
    {
        previousInventoryDrag = null;
        if (inventoryDragHighlight != null && inventoryDragHighlight.gameObject.activeSelf)
            inventoryDragHighlight.gameObject.SetActive(false);
    }

    private void UpdateInventoryDragHighlight()
    {
        var drag = DragObject.DraggableObject;
        if (!DragObject.inDrag || drag == null || inventoryEquipment == null ||
            !inventoryEquipment.isActiveAndEnabled || inventoryEquipment.root == null)
        {
            ClearInventoryDragHighlight();
            return;
        }

        if (drag != previousInventoryDrag)
        {
            ClearInventoryDragHighlight();
            previousInventoryDrag = drag;
            ShowInventoryDragHighlight(drag.GetComponent<ObjHolder>());
        }

        if (inventoryDragHighlight != null && inventoryDragHighlight.gameObject.activeSelf)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 9f);
            inventoryDragHighlight.color = new Color(1f, .79f, .30f, Mathf.Lerp(.58f, 1f, pulse));
        }
    }

    private void ShowInventoryDragHighlight(ObjHolder dragged)
    {
        var source = dragged != null ? dragged.filler : null;
        if (source == null || !source.isActiveAndEnabled || source.command != "GET_ITEMS" ||
            !source.transform.IsChildOf(inventoryWindow) || source.compatibility != inventoryEquipment.compatibility) return;

        foreach (Transform child in inventoryEquipment.root)
        {
            if (!child.gameObject.activeInHierarchy || !child.TryGetComponent<UnoSlot>(out var slot) ||
                !MainStates.MatchesEquipmentSlot(dragged.obj, slot)) continue;

            var frame = child.Find("BackpackFrame/blue")?.GetComponent<Image>();
            if (frame == null || frame.sprite == null) return;
            if (inventoryDragHighlight == null)
            {
                var overlay = new GameObject("Equip Slot Highlight", typeof(RectTransform), typeof(Image));
                overlay.layer = child.gameObject.layer;
                inventoryDragHighlight = overlay.GetComponent<Image>();
                inventoryDragHighlight.raycastTarget = false;
                inventoryDragHighlight.fillCenter = false;
            }

            var rect = inventoryDragHighlight.rectTransform;
            rect.SetParent(child, false);
            rect.SetAsLastSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = -Vector2.one * 3f;
            rect.offsetMax = Vector2.one * 3f;
            inventoryDragHighlight.sprite = frame.sprite;
            inventoryDragHighlight.type = frame.type;
            inventoryDragHighlight.gameObject.SetActive(true);
            return;
        }
    }

    [SerializeField, Min(0f)] private float battleInteractionDistance = 2f;
    [SerializeField] private Button battleAmuletPickup;
    private const string BattleAmuletItemId = "cracked_ruby_heart_amulet";
    private Transform battleExitMarker;
    private static readonly Color BattleDistanceWarningBorderColor = new Color(.65f, .47f, .24f, .9f);
    private CanvasGroup battleDistanceWarning;
    private Coroutine battleDistanceWarningRoutine;
    private readonly List<CanvasGroup> battleWorldInteractionGroups = new();
    private bool battleWorldInteractionsLocked;
    private bool BattleEncounterInProgress => battleEnemyEntrance != null || stageCombatActive ||
        stageCombatPending || MainStates.instance?.inBattle == true;

    private void RegisterBattleWorldButtons(GameObject root)
    {
        if (root == null) return;
        foreach (var button in root.GetComponentsInChildren<Button>(true))
        {
            // Crypt Inspection already uses its group to track the background sprite's visibility.
            var target = button.TryGetComponent<CanvasGroup>(out _) ? button.transform.parent.gameObject : button.gameObject;
            RegisterBattleWorldInteraction(target);
            var canvas = button.GetComponentInParent<Canvas>(true);
            if (canvas != null && canvas.rootCanvas.renderMode == RenderMode.WorldSpace)
                GuardBattleWorldButton(button);
        }
    }

    private void RegisterBattleWorldInteraction(GameObject target)
    {
        if (!target.TryGetComponent(out CanvasGroup group)) group = target.AddComponent<CanvasGroup>();
        if (battleWorldInteractionGroups.Contains(group)) return;
        group.interactable = group.blocksRaycasts = !BattleEncounterInProgress;
        group.alpha = group.interactable ? 1f : 0f;
        battleWorldInteractionGroups.Add(group);
    }

    private void GuardBattleWorldButton(Button button)
    {
        var action = button.onClick;
        for (int i = 0; i < action.GetPersistentEventCount(); i++)
        {
            if (action.GetPersistentTarget(i) != this ||
                action.GetPersistentMethodName(i) != nameof(ReturnFromBattleToMap)) continue;
            battleExitMarker = button.transform;
            break;
        }
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            if (battleEntryInProgress || !battleUI.activeInHierarchy || BattleEncounterInProgress || battleDefeatPending)
                return;
            if (!IsBattleObjectWithinReach(button.transform))
            {
                ShowBattleDistanceWarning();
                return;
            }
            HideBattleDistanceWarning();
            if (button == battleAmuletPickup && !TryCollectBattleAmulet()) return;
            action.Invoke();
        });
    }

    private bool TryCollectBattleAmulet()
    {
        var state = battleLootState;
        if (state?.mainPlayer == null || !battleAmuletPickup.isActiveAndEnabled) return false;
        if (DatabaseAll.instance == null || !DatabaseAll.instance.items.ContainsKey(BattleAmuletItemId))
        {
            Debug.LogError($"Missing item definition for {BattleAmuletItemId}.", this);
            return false;
        }

        var amulet = DatabaseAll.instance.CreateItem(BattleAmuletItemId, 1);
        pendingBattleLoot.Add(amulet);
        state.AddItem(state.mainPlayer, amulet);
        state.Save();
        return true;
    }

    private float GetBattleBacktrackDelta()
    {
        float originalLimit = -battleBacktrackDistance - BattleTravelX;
        if (battleExitMarker == null || !battleExitMarker.gameObject.activeInHierarchy) return originalLimit;

        float rear = float.PositiveInfinity;
        foreach (var member in battleMovingHeroes)
        {
            var unit = member.Hero;
            if (unit.main != null && unit.main.activeInHierarchy && unit.GetPar("health") > 0)
                rear = Mathf.Min(rear, unit.main.transform.position.x);
        }

        if (float.IsPositiveInfinity(rear)) return originalLimit;
        const float stopWithinReach = .75f;
        float exitDelta = battleExitMarker.position.x + battleInteractionDistance * stopWithinReach - rear;
        return Mathf.Min(0f, Mathf.Min(originalLimit, exitDelta));
    }

    private bool IsBattleObjectWithinReach(Transform target)
    {
        float targetX = target.position.x;
        foreach (var member in battleMovingHeroes)
        {
            var unit = member.Hero;
            if (unit.main != null && unit.main.activeInHierarchy && unit.GetPar("health") > 0 &&
                Mathf.Abs(unit.main.transform.position.x - targetX) <= battleInteractionDistance)
                return true;
        }
        return false;
    }

    private void ShowBattleDistanceWarning()
    {
        if (battleDistanceWarning == null)
        {
            var panel = new GameObject("Interaction Distance Warning", typeof(RectTransform),
                typeof(CanvasGroup), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(battleUI.transform, false);
            rect.anchorMin = new Vector2(.19f, .78f);
            rect.anchorMax = new Vector2(.81f, .78f);
            rect.sizeDelta = new Vector2(0f, 62f);
            rect.anchoredPosition = Vector2.zero;

            var background = panel.GetComponent<Image>();
            background.color = new Color(.075f, .052f, .037f, .96f);
            background.raycastTarget = false;
            AddWarningBorderEdge(rect, "Top", Vector2.up, Vector2.one, new Vector2(-1f, 0f), Vector2.one);
            AddWarningBorderEdge(rect, "Bottom", Vector2.zero, Vector2.right, -Vector2.one, Vector2.right);
            AddWarningBorderEdge(rect, "Left", Vector2.zero, Vector2.up, Vector2.left, Vector2.zero);
            AddWarningBorderEdge(rect, "Right", Vector2.right, Vector2.one, Vector2.zero, Vector2.right);
            battleDistanceWarning = panel.GetComponent<CanvasGroup>();
            battleDistanceWarning.interactable = battleDistanceWarning.blocksRaycasts = false;

            var caption = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            var label = caption.GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(14f, 4f);
            label.rectTransform.offsetMax = new Vector2(-14f, -4f);
            label.text = "You need to come closer to interact with an object";
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(.98f, .89f, .73f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 27f;
            label.raycastTarget = false;
        }

        if (battleDistanceWarningRoutine != null) StopCoroutine(battleDistanceWarningRoutine);
        battleDistanceWarning.alpha = 1f;
        battleDistanceWarning.transform.SetAsLastSibling();
        battleDistanceWarning.gameObject.SetActive(true);
        battleDistanceWarningRoutine = StartCoroutine(FadeBattleDistanceWarning());
    }

    private static void AddWarningBorderEdge(RectTransform parent, string edgeName,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var edge = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
        edge.layer = parent.gameObject.layer;
        var rect = (RectTransform)edge.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        var image = edge.GetComponent<Image>();
        image.color = BattleDistanceWarningBorderColor;
        image.raycastTarget = false;
    }

    private IEnumerator FadeBattleDistanceWarning()
    {
        yield return new WaitForSecondsRealtime(2f);
        const float duration = .28f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            battleDistanceWarning.alpha = 1f - elapsed / duration;
            yield return null;
        }
        battleDistanceWarning.alpha = 0f;
        battleDistanceWarning.gameObject.SetActive(false);
        battleDistanceWarningRoutine = null;
    }

    private void HideBattleDistanceWarning()
    {
        if (battleDistanceWarningRoutine != null) StopCoroutine(battleDistanceWarningRoutine);
        battleDistanceWarningRoutine = null;
        if (battleDistanceWarning != null) battleDistanceWarning.gameObject.SetActive(false);
    }

    private void UpdateBattleWorldInteractions()
    {
        bool locked = battleUI != null && battleUI.activeInHierarchy &&
            (BattleEncounterInProgress || battleDefeatPending);
        if (locked && !battleWorldInteractionsLocked)
        {
            HideBattleDistanceWarning();
            battleUI.transform.Find("UI Crypt Inspection")?.gameObject.SetActive(false);
            battleUI.transform.Find("UI Amulet Inspection")?.gameObject.SetActive(false);
            var state = MainStates.instance;
            if (state != null && battleGroundLoot.Contains(state.curLoot))
            {
                if (BattleChest != null) BattleChest.SetActive(false);
                state.curLoot = null;
            }
        }
        battleWorldInteractionsLocked = locked;
        float targetAlpha = locked ? 0f : 1f;
        const float fadeSeconds = .25f;
        float fadeStep = Time.unscaledDeltaTime / fadeSeconds;
        for (int i = battleWorldInteractionGroups.Count - 1; i >= 0; i--)
        {
            var group = battleWorldInteractionGroups[i];
            if (group == null)
            {
                battleWorldInteractionGroups.RemoveAt(i);
                continue;
            }

            if (group.interactable == locked) group.interactable = !locked;
            if (group.blocksRaycasts == locked) group.blocksRaycasts = !locked;
            if (group.alpha != targetAlpha) group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeStep);
        }
    }

    private bool stageCombatActive;
    private bool stageCombatPending;
    private bool stageEncounterHasBoss;
    private bool stageEncounterHasCultistBoss;
    [SerializeField] private CanvasGroup battleVictoryBanner;
    [SerializeField] private Graphic[] battleVictoryEchoes;
    [SerializeField] private CanvasGroup battleDefeatBanner;
    [SerializeField] private Graphic[] battleDefeatEchoes;
    [SerializeField] private GameObject battleDefeatPopup;
    private bool battleDefeatPending;
    [SerializeField] private CanvasGroup battleAmbushBanner;
    [SerializeField] private Graphic[] battleAmbushEchoes;
    [SerializeField] private AudioClip battleAmbushSound;
    [SerializeField, Range(0f, 1f)] private float battleAmbushVolumeScale = 1f;
    [SerializeField] private GameObject battleTutorial;
    private Coroutine battleAnnouncementRoutine;

    private static bool HasLivingStageUnit(List<GameObject> units)
    {
        foreach (var unit in units)
            if (unit != null && unit.TryGetComponent<ObjHolder>(out var holder) &&
                holder.obj != null && holder.obj.GetPar("health") > 0)
                return true;
        return false;
    }

    private static bool HasStageActionInProgress(List<GameObject> units)
    {
        foreach (var unit in units)
            if (unit != null && unit.TryGetComponent<UnitActionTracker>(out var tracker) && tracker.Busy)
                return true;
        return false;
    }

    private void CheckStageCombatOutcome()
    {
        if (!stageCombatActive) return;
        bool alliesAlive = HasLivingStageUnit(battleInventoryHeroes);
        bool enemiesAlive = HasLivingStageUnit(battleSpawnedEnemies);
        if (alliesAlive && enemiesAlive) return;
        if (HasStageActionInProgress(battleInventoryHeroes) || HasStageActionInProgress(battleSpawnedEnemies)) return;

        StopStageCombat();
        ModelStatistics.instance.SetStatValueForce("battle", 1);
        if (!alliesAlive)
        {
            ShowBattleDefeat();
            return;
        }
        wonBattleEncounters++;
        var entrance = Array.Find(battleLocations, location =>
            location?.backgroundRoot && location.backgroundRoot.activeInHierarchy && location.finaleMarker);
        var marker = entrance != null ? entrance.finaleMarker : battleFinaleMarker;
        if (marker != null && CanOpenBattleFinale)
        {
            var surface = marker.GetComponentInParent<SpriteRenderer>();
            if (surface != null && marker.TryGetComponent<Canvas>(out var markerCanvas))
            {
                markerCanvas.sortingLayerID = surface.sortingLayerID;
                markerCanvas.sortingOrder = surface.sortingOrder + 1;
            }
            marker.SetActive(true);
        }
        if (stageEncounterHasCultistBoss) DarkQuestList.Complete(DarkQuestList.Cultist);
        AwardStageExperience(stageEncounterHasBoss ? 100 : 50);
        ShowBattleAnnouncement(battleVictoryBanner, battleVictoryEchoes, hold: 2.7f);
    }

    private void ShowBattleDefeat()
    {
        if (battleDefeatPopup == null) return;
        battleDefeatPending = true;
        SetBattleWalking(false);
        ShowBattleAnnouncement(battleDefeatBanner, battleDefeatEchoes, hold: 2.7f, onFinished: () =>
        {
            battleDefeatPopup.transform.SetAsLastSibling();
            battleDefeatPopup.SetActive(true);
        });
    }

    private void ResetBattleDefeat()
    {
        battleDefeatPending = false;
        if (battleDefeatPopup != null) battleDefeatPopup.SetActive(false);
    }

    private void AwardStageExperience(int amount)
    {
        var state = MainStates.instance;
        foreach (var member in battleMovingHeroes)
        {
            if (!member.Participated) continue;
            float previousLevel = member.InventoryHero.GetPar("level");
            state.AddItem(member.InventoryHero, "exp", amount);

            // Keep surviving combat copies current for the next encounter in this run.
            if (member.Hero.main == null || member.Hero.GetPar("health") <= 0) continue;
            var savedProgress = member.InventoryHero.upgradePars;
            var activeProgress = member.Hero.upgradePars;
            activeProgress["exp"] = savedProgress["exp"];
            activeProgress["level"] = savedProgress["level"];
            activeProgress["c_exp"] = savedProgress["c_exp"];
            activeProgress["max_c_exp"] = savedProgress["max_c_exp"];
            bool leveledUp = member.InventoryHero.GetPar("level") > previousLevel;
            member.Hero.RecalcPars(showVitalNumbers: !leveledUp);
            if (leveledUp)
                StartCoroutine(ShowBattleHeroLevelUp(member.Hero));
        }

        state.Save();
    }

    private GameObject battleLevelUpEffectPrefab;

    private IEnumerator ShowBattleHeroLevelUp(RObj hero)
    {
        if (!(battleUI.transform is RectTransform parent)) yield break;
        var canvas = parent.GetComponentInParent<Canvas>();
        var worldCamera = battleBarsCamera != null && battleBarsCamera.isActiveAndEnabled ? battleBarsCamera : Camera.main;
        if (canvas == null || worldCamera == null) yield break;

        canvas = canvas.rootCanvas;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var visual = hero.visMain != null ? hero.visMain.transform : hero.main.transform;
        var head = visual.Find("head");
        var visualRect = visual as RectTransform;
        var popup = new GameObject("Hero Level Up", typeof(RectTransform), typeof(CanvasGroup));
        popup.layer = battleUI.layer;
        var rect = (RectTransform)popup.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(220f, 60f);
        var group = popup.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        if (battleLevelUpEffectPrefab == null)
            battleLevelUpEffectPrefab = Resources.Load<GameObject>("ForgeTextEffect26");
        if (battleLevelUpEffectPrefab != null)
        {
            var effect = Instantiate(battleLevelUpEffectPrefab, rect, false);
            effect.transform.localScale = new Vector3(20f, 12f, 1f);
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>())
            {
                var settings = particles.main;
                settings.useUnscaledTime = true;
            }
        }

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.layer = popup.layer;
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        var bannerLabel = battleVictoryBanner != null ? battleVictoryBanner.GetComponentInChildren<TMP_Text>(true) : null;
        if (bannerLabel != null) label.font = bannerLabel.font;
        label.text = "LEVEL UP!";
        label.fontSize = 32f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, .89f, .53f);
        label.raycastTarget = false;

        const float lifetime = 2.6f;
        var endOfFrame = new WaitForEndOfFrame();
        float start = Time.unscaledTime;
        while (rect != null && battleUI.activeInHierarchy && hero.main != null && hero.main.activeInHierarchy)
        {
            float elapsed = Time.unscaledTime - start;
            if (elapsed >= lifetime) break;
            var world = head != null ? head.position : visualRect != null
                ? visualRect.TransformPoint(new Vector3(visualRect.rect.center.x, visualRect.rect.yMax))
                : visual.position + Vector3.up;
            var screen = worldCamera.WorldToScreenPoint(world);
            if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var point))
            {
                rect.localPosition = point + Vector2.up * Mathf.Lerp(32f, 48f, elapsed / lifetime);
                group.alpha = Mathf.Min(Mathf.Clamp01(elapsed / .18f), Mathf.Clamp01((lifetime - elapsed) / .55f));
            }
            else group.alpha = 0f;
            yield return endOfFrame;
        }

        if (popup != null) Destroy(popup);
    }

    private void ShowBattleTutorial()
    {
        if (battleTutorial == null || !battleUI.activeInHierarchy || !heroes.activeInHierarchy) return;
        battleTutorial.transform.SetAsLastSibling();
        battleTutorial.SetActive(true);
    }

    private void ShowBattleAnnouncement(CanvasGroup banner, Graphic[] echoes, float hold, Action onFinished = null)
    {
        if (banner == null)
        {
            onFinished?.Invoke();
            return;
        }
        HideBattleAnnouncement();
        battleAnnouncementRoutine = StartCoroutine(AnimateBattleAnnouncement(banner, echoes, hold, onFinished));
    }

    private void HideBattleAnnouncement()
    {
        if (battleAnnouncementRoutine != null) StopCoroutine(battleAnnouncementRoutine);
        battleAnnouncementRoutine = null;
        if (battleVictoryBanner != null) battleVictoryBanner.gameObject.SetActive(false);
        if (battleDefeatBanner != null) battleDefeatBanner.gameObject.SetActive(false);
        if (battleAmbushBanner != null) battleAmbushBanner.gameObject.SetActive(false);
    }

    private IEnumerator AnimateBattleAnnouncement(CanvasGroup banner, Graphic[] echoes, float hold, Action onFinished)
    {
        const float fadeIn = .4f;
        const float fadeOut = .65f;
        banner.alpha = 0;
        banner.transform.SetAsLastSibling();
        banner.gameObject.SetActive(true);
        float started = Time.unscaledTime;
        while (banner != null && battleUI.activeInHierarchy)
        {
            float elapsed = Time.unscaledTime - started;
            if (elapsed >= fadeIn + hold + fadeOut) break;
            float appear = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / fadeIn));
            float disappear = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - fadeIn - hold) / fadeOut));
            banner.alpha = appear * (1 - disappear);
            banner.transform.localScale = Vector3.one * Mathf.Lerp(.96f, 1, appear);
            AnimateAnnouncementEchoes(echoes, elapsed);
            yield return null;
        }
        if (banner != null) banner.gameObject.SetActive(false);
        battleAnnouncementRoutine = null;
        if (battleUI.activeInHierarchy) onFinished?.Invoke();
    }

    private static void AnimateAnnouncementEchoes(Graphic[] echoes, float elapsed)
    {
        if (echoes == null) return;
        const float echoDuration = .82f;
        for (int i = 0; i < echoes.Length; i++)
        {
            var echo = echoes[i];
            if (echo == null) continue;
            float time = elapsed - i * .065f;
            bool visible = time > 0 && time < echoDuration;
            if (echo.enabled != visible) echo.enabled = visible;
            if (!visible) continue;
            float progress = time / echoDuration;
            float spread = 1 - Mathf.Pow(1 - progress, 2);
            float scale = 1 + spread * (.08f + i * .06f);
            echo.rectTransform.localScale = new Vector3(scale, Mathf.Lerp(1, scale, .55f), 1);

            float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / .15f));
            float fade = 1 - Mathf.SmoothStep(0, 1, (progress - .19f) / .81f);
            var color = echo.color;
            color.a = (.46f - i * .105f) * rise * fade;
            if (echo.color.a != color.a) echo.color = color;
        }
    }

    private void PrepareStageCombat(RObj unit)
    {
        // Inventory clones may inherit this tag, but their new RID must be registered separately.
        unit.META_TAGS.RemoveAll(meta => meta == "sword");
        unit.AddMeta("sword");
        MainStates.instance.all[unit.RID] = unit;
        unit.AddViz("combat#no:1");
        foreach (var skill in unit.actSkills) skill.SetPar("action_req", -1);
    }

    private bool StageCombatReady()
    {
        foreach (var bar in battleHeroBars)
        {
            var unit = bar.Hero;
            if (unit?.main == null || unit.GetPar("health") <= 0) continue;
            if (!unit.HasVis("combat")) return false;
            var combat = unit.visuals["combat"].GetComponent<XDcombat>();
            if (combat == null || combat.mon != unit) return false;
        }
        return battleHeroBars.Count > 0;
    }

    private void StopStageCombat()
    {
        if (battleTutorial != null) battleTutorial.SetActive(false);
        if (battleEnemyEntrance != null)
        {
            StopCoroutine(battleEnemyEntrance);
            battleEnemyEntrance = null;
        }
        if (!stageCombatActive && !stageCombatPending) return;
        stageCombatActive = stageCombatPending = false;
        var state = MainStates.instance;
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }
        if (state != null)
        {
            state.inBattle = false;
            state.InIteration = false;
            foreach (var bar in battleHeroBars)
            {
                var unit = bar.Hero;
                if (unit == null) continue;
                state.awaitUnits.Remove(unit.RID);
                if (state.allMetas.TryGetValue(unit.RID, out var meta) && ReferenceEquals(meta, unit))
                    state.allMetas.Remove(unit.RID);
            }
        }
    }


    public void ReturnFromBattleToMap()
    {
        if (!battleDefeatPending) LeaveBattle(showMissionMap: true);
    }

    public void ReturnFromDefeatToTown()
    {
        if (battleDefeatPending && battleDefeatPopup != null && battleDefeatPopup.activeInHierarchy)
            LeaveBattle(showMissionMap: false);
    }

    private void LeaveBattle(bool showMissionMap)
    {
        if (battleEntryInProgress || !battleUI.activeInHierarchy || BattleEncounterInProgress) return;

        battleEntryInProgress = true;
        SetBattleWalking(false);
        infoBattle.SetActive(false);
        var townObjects = new List<GameObject> { managment };
        townObjects.AddRange(deactivateBattle);
        if (showMissionMap) townObjects.Add(map);

        var battleObjects = new List<GameObject> { heroes };
        battleObjects.AddRange(battleBgs);
        if (!showMissionMap) battleObjects.Add(map);

        Transitioner.instance.Simple(battleUI, townObjects,
            end: () => battleEntryInProgress = false,
            toDeactivate: battleObjects,
            prepare: ClearBattleStage);
    }

    private void ClearBattleStage()
    {
        ClearBattleFogWake();
        RestoreBattleLocation();
        HideBattleDistanceWarning();
        ResetBattleDefeat();
        wonBattleEncounters = 0;
        if (battleFinaleMarker != null) battleFinaleMarker.SetActive(false);
        foreach (var location in battleLocations)
            if (location?.finaleMarker && location.finaleMarker.activeSelf) location.finaleMarker.SetActive(false);
        if (battleFinalePopup != null) battleFinalePopup.SetActive(false);
        StopStageCombat();
        HideBattleAnnouncement();
        RestoreBattleCamera();
        ResetBattleApproachDialogue();
        foreach (var spawned in battleInventoryHeroes)
        {
            if (spawned == null) continue;
            var oldHolder = spawned.GetComponent<ObjHolder>();
            if (oldHolder != null && oldHolder.obj != null) RemoveBattleEnemyData(oldHolder.obj);
            spawned.SetActive(false);
            Destroy(spawned);
        }
        battleInventoryHeroes.Clear();
        battleMovingHeroes.Clear();
        battleHeroBars.Clear();
        battleWalking = false;
        ClearBattleEnemies();
        ClearStagedCoffins();
        ClearBattleLootPouches();
        StopTrackingBattleLoot();
    }

    private void SpawnInventoryHeroes(string location)
    {
        var state = MainStates.instance;
        var resources = ResourceHolder.instance;
        var positions = heroes != null ? heroes.transform.Find("heroes") : null;
        if (state == null || state.mainPlayer == null || resources == null ||
            DatabaseAll.instance == null || positions == null || positions.childCount == 0)
        {
            Debug.LogWarning("Cannot spawn inventory heroes: missing player, resources or HEROES/heroes positions.", this);
            return;
        }

        ClearBattleStage();
        ApplyBattleLocation(location);
        ReadBattleEncounterConfig(location);
        var flock = heroes.transform.Find("Raven Flock");
        battleRavens = flock != null ? flock.GetComponentsInChildren<RavenNpc>(true) : Array.Empty<RavenNpc>();
        ravenTakeoffCallback ??= PlayRavenTakeoffSound;
        foreach (var raven in battleRavens) raven.ResetBattleFlight();
        var dialogue = battleUI != null ? battleUI.transform.Find("dialogViewTest") : null;
        battleApproachDialogue = null;
        battleApproachDialogueText = null;
        if (dialogue != null)
        {
            if (!dialogue.TryGetComponent(out battleApproachDialogue)) battleApproachDialogue = dialogue.gameObject.AddComponent<CanvasGroup>();
            var message = dialogue.Find("dialogueMain/dialogueText");
            battleApproachDialogueText = message != null ? message.GetComponent<TMP_Text>() : null;
            ravenDialogueLine = battleApproachDialogueText != null ? battleApproachDialogueText.text : null;
            battleApproachDialogue.blocksRaycasts = false;
            battleApproachDialogue.alpha = 0f;
            UseHollowDialogueBorder(dialogue.Find("dialogueMain/Panel edge"));
            UseHollowDialogueBorder(dialogue.Find("dialogueMain/Voice pointer"));
        }
        battlePartyStartFrontX = float.NegativeInfinity;
        BeginBattleLootTracking(state);
        state.NaprigApproachMoved -= TrackNaprigFootsteps;
        state.NaprigApproachMoved += TrackNaprigFootsteps;
        if (SkillExecutor.instance != null)
        {
            SkillExecutor.instance.StageEnemySummon -= TrySummonStageEnemy;
            SkillExecutor.instance.StageEnemySummon += TrySummonStageEnemy;
        }

        int index = 0;
        int columns = positions.childCount;
        var turnPanel = battleUI?.GetComponent<BattleTurnPanel>();
        foreach (var hero in state.mainPlayer.inventory)
        {
            if (hero == null || hero.it != ItemType.monster || hero.dbObj == null) continue;
            if (!resources.monsters.TryGetValue(hero.dbObj.ID, out var prefab) || prefab == null)
            {
                Debug.LogWarning($"No monster prefab for inventory hero '{hero.dbObj.ID}'.", this);
                continue;
            }

            var slot = positions.GetChild(index % columns);
            var position = slot.position + positions.TransformVector(Vector3.down * (1.5f * (index / columns)));
            var copy = hero.Clone();
            copy.RID = "battle_hero_" + Guid.NewGuid().ToString("N");
            // Heroes loaded from an older save may not have the ultimate from the current config.
            foreach (var id in copy.dbObj.skills)
                if (SkillExecutor.IsDarkHeroUltimate(id) && DatabaseAll.instance.skills.ContainsKey(id) && !copy.actSkills.Exists(skill => skill.dbID == id))
                    copy.actSkills.Add(DatabaseAll.instance.CreateProjectile(copy, id, Vector3.zero, false, false));
            var visual = DatabaseAll.instance.CreateOnlyVizual(copy, position);
            battleInventoryHeroes.Add(visual);
            visual.transform.SetParent(heroes.transform, true);
            copy.Position = position;
            battlePartyStartFrontX = Mathf.Max(battlePartyStartFrontX, position.x);
            copy.SetScale(true);
            PrepareBattleHeroCanvas(copy, slot);
            AddBattleHeroShadow(copy, slot);
            var video = copy.visMain.GetComponent<UiLoopVideo>();
            copy.AddViz(video != null ? "animator" : "animator#pr:1");
            copy.AddViz("coll#val:1.3,scale:1.3");
            copy.AddViz("dmg_track");
            copy.AddViz("death");
            PrepareStageCombat(copy);
            if (turnPanel != null) BattleEnemyClick.Attach(copy, turnPanel);
            battleMovingHeroes.Add(new BattleHeroMovement
            {
                Hero = copy, InventoryHero = hero, Video = video, HasWalk = video != null && video.HasAnimation("walk"),
                Feet = copy.visMain.transform.Find("legs"), FogStepRemaining = index % 3 * .13f
            });
            index++;
        }

        if (battleInventoryHeroes.Count > 0)
        {
            for (int encounter = 0; encounter < battleEncounters.Count; encounter++)
            {
                float offset = Mathf.Max(0f, battleEncounters[encounter].X - battlePartyStartFrontX);
                SpawnBattleEnemies(encounter, offset, stageCoffins: true);
            }
        }

        turnPanel?.SetStageParty(battleInventoryHeroes);
        BindBattleHeroBars();

        // Keep the position markers, but hide their placeholder portraits.
        for (int i = 0; i < columns; i++)
        {
            var placeholder = positions.GetChild(i).GetComponent<SpriteRenderer>();
            if (placeholder != null) placeholder.enabled = false;
        }
    }


    private readonly List<GameObject> battleSpawnedEnemies = new List<GameObject>();
    private readonly Dictionary<(int Encounter, int Entry), RObj> stagedCoffins = new();

    private void ClearStagedCoffins()
    {
        foreach (var enemy in stagedCoffins.Values)
        {
            RemoveBattleEnemyData(enemy);
            if (enemy.main == null) continue;
            enemy.main.SetActive(false);
            Destroy(enemy.main);
        }
        stagedCoffins.Clear();
    }

    private void ClearBattleEnemies()
    {
        var state = MainStates.instance;
        if (state != null) state.lastTargetSelected = null;
        foreach (var spawned in battleSpawnedEnemies)
        {
            if (spawned == null) continue;
            var holder = spawned.GetComponent<ObjHolder>();
            if (holder != null && holder.obj != null) RemoveBattleEnemyData(holder.obj);
            spawned.SetActive(false);
            Destroy(spawned);
        }
        battleSpawnedEnemies.Clear();
        cultistSummon = null;
        var positions = heroes != null ? heroes.transform.Find("enemy") : null;
        if (positions == null) return;
        foreach (Transform slot in positions)
            if (slot.TryGetComponent<SpriteRenderer>(out var placeholder)) placeholder.enabled = false;
    }

    private void ReadBattleEncounterConfig(string location)
    {
        const string key = "battle_encounter";
        battleEncounters.Clear();
        nextBattleEncounter = 0;

        bool found = location != null && AddBattleEncounters($"{key}_{location}");
        if (!found) found = AddBattleEncounters(key);

        // Older configs still use the scene marker and the original roster.
        if (!found && battleEncounterTrigger != null)
            battleEncounters.Add((battleEncounterTrigger.position.x, 0, new[] { "cultist_boss" }));

        battleEncounters.Sort((left, right) =>
        {
            int byPosition = left.X.CompareTo(right.X);
            return byPosition != 0 ? byPosition : left.Order.CompareTo(right.Order);
        });
    }

    private bool AddBattleEncounters(string key)
    {
        var config = ConfigLoader.Instance;
        if (config == null) return false;

        string prefix = key + "_";
        bool found = false;
        foreach (var entry in config.metaConf)
        {
            int order = 0;
            if (entry.Key != key && (!entry.Key.StartsWith(prefix, StringComparison.Ordinal) ||
                !int.TryParse(entry.Key.Substring(prefix.Length), out order) || order < 1))
                continue;

            found = true;
            var encounter = entry.Value;
            var roster = encounter.stringVal?.Trim();
            if (string.IsNullOrEmpty(roster) || roster == "x" ||
                float.IsNaN(encounter.val) || float.IsInfinity(encounter.val)) continue;

            var ids = roster.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length > 0) battleEncounters.Add((encounter.val, order, ids));
        }
        return found;
    }

    private void SpawnBattleEnemies(int encounter, float formationOffsetX, bool stageCoffins = false)
    {
        var positions = heroes != null ? heroes.transform.Find("enemy") : null;
        if (positions == null || positions.childCount == 0 || MainStates.instance == null ||
            ResourceHolder.instance == null || DatabaseAll.instance == null) return;

        int lastSlotIndex = positions.childCount - 1;
        var lastSlot = positions.GetChild(lastSlotIndex);
        float spacing = lastSlotIndex > 0
            ? Mathf.Max(1.75f, lastSlot.position.x - positions.GetChild(lastSlotIndex - 1).position.x)
            : 1.75f;
        int spawnedCount = 0;
        var enemyIds = battleEncounters[encounter].EnemyIds;
        for (int entry = 0; entry < enemyIds.Length; entry++)
        {
            var id = enemyIds[entry].Trim();
            if (id.Length == 0) continue;

            var slot = positions.GetChild(Mathf.Min(spawnedCount, lastSlotIndex));
            float extraX = Mathf.Max(0, spawnedCount - lastSlotIndex) * spacing;
            var position = slot.position + Vector3.right * (formationOffsetX + extraX);
            if (battleInventoryHeroes.Count > 0) position.y = battleInventoryHeroes[0].transform.position.y;
            var key = (encounter, entry);

            if (stageCoffins)
            {
                if (!HasStageEnemyAssets(id)) continue;
                spawnedCount++;
                if (id != "cultist_boss") continue;

                var preview = CreateStageEnemyVisual(id, slot, position);
                var video = preview.visMain.GetComponent<UiLoopVideo>();
                if (video != null && video.HasAnimation("appear"))
                {
                    video.HoldFirstFrame("appear");
                    video.GetComponentInChildren<IBattleEntranceEffect>()?.Cover();
                }
                stagedCoffins.Add(key, preview);
            }
            else if (stagedCoffins.Remove(key, out var coffin))
            {
                ActivateStageEnemy(coffin, slot, hasLoot: true);
                spawnedCount++;
            }
            else if (CreateStageEnemy(id, slot, position, hasLoot: true) != null)
            {
                spawnedCount++;
            }
        }
    }

    private const float EnemyAppearanceDecodeGrace = 5f;
    private RObj cultistSummon;

    private bool TrySummonStageEnemy(RObj caster, string id)
    {
        if (!stageCombatActive || caster?.dbID != "cultist_boss" || caster.main == null ||
            !caster.main.activeInHierarchy || !battleSpawnedEnemies.Contains(caster.main)) return false;
        if (cultistSummon?.main != null && cultistSummon.main.activeInHierarchy && cultistSummon.GetPar("health") > 0)
            return false;

        var slots = heroes.transform.Find("enemy");
        if (slots == null || slots.childCount == 0) return false;
        var slot = slots.GetChild(Mathf.Min(1, slots.childCount - 1));
        battleSpawnedEnemies.RemoveAll(unit => unit == null);
        cultistSummon = CreateStageEnemy(id, slot, caster.main.transform.position + Vector3.left * 1.75f,
            hasLoot: false);
        if (cultistSummon == null) return false;
        StartCoroutine(PlaySummonEntrance(caster, cultistSummon));
        return true;
    }

    private IEnumerator PlaySummonEntrance(RObj caster, RObj summon)
    {
        using var action = UnitActionTracker.Begin(caster);
        bool IsPresent() => stageCombatActive && battleUI.activeInHierarchy && ReferenceEquals(cultistSummon, summon) &&
            summon.main != null && summon.main.activeInHierarchy && summon.GetPar("health") > 0;

        var video = summon.visMain.GetComponent<UiLoopVideo>();
        if (video != null && video.HasAnimation("appear"))
        {
            video.Play("appear");
            float deadline = Time.unscaledTime + video.GetAnimationDuration("appear") + EnemyAppearanceDecodeGrace;
            while (IsPresent() && !video.IsAnimationFinished("appear") && Time.unscaledTime < deadline)
                yield return null;

            if (!IsPresent()) yield break;
            video.Play("idle");
            deadline = Time.unscaledTime + EnemyAppearanceDecodeGrace;
            while (IsPresent() && video.HasAnimation("idle") && !video.IsAnimationVisible("idle") &&
                   Time.unscaledTime < deadline)
                yield return null;
        }

        if (!IsPresent()) yield break;
        PrepareStageCombat(summon);
        BattleEnemyClick.Attach(summon);
        BindBattleHeroBars();
    }

    private static bool HasStageEnemyAssets(string id) =>
        DatabaseAll.instance.heroes.ContainsKey(id) &&
        ResourceHolder.instance.monsters.TryGetValue(id, out var prefab) && prefab != null;

    private RObj CreateStageEnemy(string id, Transform slot, Vector3 position, bool hasLoot)
    {
        if (!HasStageEnemyAssets(id))
        {
            Debug.LogWarning($"Cannot spawn battle enemy '{id}': missing hero config or monster prefab.", this);
            return null;
        }

        var enemy = CreateStageEnemyVisual(id, slot, position);
        ActivateStageEnemy(enemy, slot, hasLoot);
        return enemy;
    }

    private RObj CreateStageEnemyVisual(string id, Transform slot, Vector3 position)
    {
        // Battle stage visuals do not participate in the overworld distance culling (allMons).
        var enemy = new RObj(id, 1, 1, false, position, false, ItemType.monster, isEnemy: true);
        DatabaseAll.instance.CreateOnlyVizual(enemy, position);
        enemy.main.transform.SetParent(heroes.transform, true);
        enemy.Position = position;
        enemy.SetScale(false);
        float height = id == "corrupted_dragon" ? 1.32f :
            id == "cultist_boss" || enemy.GetPar("is_boss") > 0 ? 1.5f : 1f;
        PrepareBattleHeroCanvas(enemy, slot, height);
        AddBattleHeroShadow(enemy, slot);
        return enemy;
    }

    private void ActivateStageEnemy(RObj enemy, Transform slot, bool hasLoot)
    {
        battleSpawnedEnemies.Add(enemy.main);
        enemy.AddViz(enemy.visMain.GetComponent<UiLoopVideo>() != null ? "animator" : "animator#pr:1");
        enemy.AddViz("coll#val:1.3,scale:1.3");
        enemy.AddViz("dmg_track");
        if (hasLoot) enemy.AddViz("drop");
        if (battleLootPouchSprite != null && enemy.visuals.TryGetValue("drop", out var drop) && drop != null &&
            drop.TryGetComponent<XDdrop>(out var dropBehavior))
        {
            var marker = slot.GetComponent<SpriteRenderer>();
            int layer = marker != null ? marker.sortingLayerID : 0;
            int order = marker != null ? marker.sortingOrder + 1 : 101;
            dropBehavior.UseGroundPouch((unit, items) => SpawnBattleLootPouch(unit, items, layer, order));
        }
        enemy.AddViz("death");
    }

    private IEnumerator PlayBattleEnemyEntrance()
    {
        var appearing = new List<(UiLoopVideo Video, float? PlayAt, float Deadline)>();
        foreach (var spawned in battleSpawnedEnemies)
        {
            var enemy = spawned.GetComponent<ObjHolder>().obj;
            var video = enemy.visMain.GetComponent<UiLoopVideo>();
            if (video == null || !video.HasAnimation("appear")) continue;
            float delay = video.GetComponentInChildren<IBattleEntranceEffect>()?.BeginReveal() ?? 0f;
            float start = Time.unscaledTime + delay;
            if (delay <= 0f) video.Play("appear");
            appearing.Add((video, delay > 0f ? start : (float?)null, start + video.GetAnimationDuration("appear") + EnemyAppearanceDecodeGrace));
        }

        // Each enemy starts preparing idle as soon as its own clip ends.
        var enteringIdle = new List<UiLoopVideo>(appearing.Count);
        do
        {
            yield return null;
            for (int i = appearing.Count - 1; i >= 0; i--)
            {
                var (video, playAt, deadline) = appearing[i];
                if (video != null && playAt.HasValue)
                {
                    if (Time.unscaledTime < playAt.Value) continue;
                    video.Play("appear");
                    appearing[i] = (video, null, deadline);
                    continue;
                }
                if (video != null && !video.IsAnimationFinished("appear") && Time.unscaledTime < deadline) continue;
                if (video != null)
                {
                    video.Play("idle");
                    enteringIdle.Add(video);
                }
                appearing.RemoveAt(i);
            }
        } while (appearing.Count > 0);

        float idleDeadline = Time.unscaledTime + EnemyAppearanceDecodeGrace;
        while (Time.unscaledTime < idleDeadline &&
               enteringIdle.Exists(video => video != null && video.HasAnimation("idle") && !video.IsAnimationVisible("idle")))
            yield return null;

        battleEnemyEntrance = null;
        if (battleSpawnedEnemies.Count == 0 || battleInventoryHeroes.Count == 0) yield break;
        stageEncounterHasBoss = false;
        stageEncounterHasCultistBoss = false;
        foreach (var spawned in battleSpawnedEnemies)
        {
            var enemy = spawned.GetComponent<ObjHolder>().obj;
            if (enemy.dbID == "cultist_boss") stageEncounterHasCultistBoss = true;
            if (stageEncounterHasCultistBoss || enemy.GetPar("is_boss") > 0) stageEncounterHasBoss = true;
            PrepareStageCombat(enemy);
            BattleEnemyClick.Attach(enemy);
        }
        var state = MainStates.instance;
        foreach (var member in battleMovingHeroes)
        {
            var ally = member.Hero;
            member.Participated = ally.main != null && ally.main.activeInHierarchy && ally.GetPar("health") > 0;
            if (!member.Participated) continue;
            state.allMetas[ally.RID] = ally;
            state.awaitUnits[ally.RID] = 1;
        }

        BindBattleHeroBars();
        ModelStatistics.instance.SetStatValue("battle", 2);
        stageCombatActive = stageCombatPending = true;
        state.inBattle = true;
    }

    private void SpawnBattleLootPouch(RObj unit, List<Bon> drops, int sortingLayer, int sortingOrder)
    {
        var inventory = new RObj();
        var state = MainStates.instance;
        foreach (var drop in drops)
        {
            if (drop.Value <= 0 || !ResourceHolder.instance.items.ContainsKey(drop.Key)) continue;
            var item = DatabaseAll.instance.CreateItem(drop.Key, drop.Value, withEmpty: false, withVisual: false);
            if (item.it == ItemType.item && item.dbObj.pars.TryGetValue("slot", out var slot) && slot >= 0 &&
                ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.randomize_drop_stats) > 0)
                state.RandomizeItemStats(item);
            item.index = inventory.GetFreeIndex(item.dbObj.sizeX, item.dbObj.sizeY);
            item.owner = inventory;
            inventory.inventory.Add(item);
            if (battleItems != null) pendingBattleLoot.Add(item);
        }
        if (inventory.inventory.Count == 0) return;

        var ground = unit.visMain != null ? unit.visMain.transform.Find("legs") : null;
        inventory.Position = ground != null ? ground.position : unit.main.transform.position;
        var pouch = new GameObject("DarkPouch", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster),
            typeof(Image), typeof(Button));
        inventory.main = pouch;
        pouch.layer = battleUI.layer;
        var rect = (RectTransform)pouch.transform;
        rect.SetParent(heroes.transform, false);
        rect.pivot = new Vector2(.5f, 0);
        rect.sizeDelta = new Vector2(64, 64);
        rect.localScale = Vector3.one * .009f;
        rect.position = inventory.Position;
        var canvas = pouch.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingLayerID = sortingLayer;
        canvas.sortingOrder = sortingOrder;

        var image = pouch.GetComponent<Image>();
        image.sprite = battleLootPouchSprite;
        image.preserveAspect = true;
        var button = pouch.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => OpenBattleLootPouch(inventory));
        battleGroundLoot.Add(inventory);
        RegisterBattleWorldInteraction(pouch);
        GuardBattleWorldButton(button);
    }

    private void OpenBattleLootPouch(RObj pouch)
    {
        if (BattleEncounterInProgress) return;
        var state = MainStates.instance;
        var chest = BattleChest;
        if (state == null || chest == null || pouch.main == null) return;
        if (originalChestSiblingIndex < 0) originalChestSiblingIndex = chest.transform.GetSiblingIndex();
        SoundManager.instance.PlayAny("chest_open");
        state.curLoot = pouch;
        if (battleLootChest != null) battleLootChest.enabled = true;
        chest.transform.SetAsLastSibling();
        if (!chest.activeSelf) chest.SetActive(true);
        else UIfiller.GlobalRefresh();
    }

    public void CollectDisplayedBattleLoot()
    {
        if (BattleEncounterInProgress) return;
        var state = MainStates.instance;
        var pouch = state?.curLoot;
        if (pouch == null || battleLootChest == null || !battleLootChest.isActiveAndEnabled) return;
        if (!battleGroundLoot.Contains(pouch) || pouch.main == null) return;
        if (!IsBattleObjectWithinReach(pouch.main.transform))
        {
            battleLootChest.gameObject.SetActive(false);
            ShowBattleDistanceWarning();
            return;
        }

        // Snapshot the visible rewards because AddItem changes the pouch inventory.
        var rewards = pouch.inventory.FindAll(item => item.GetPar("amount") > 0);
        int count = Mathf.Min(rewards.Count, battleLootChest.FixedSlotCount);
        for (int i = 0; i < count; i++)
        {
            var item = rewards[i];
            state.AddItem(state.mainPlayer, item);
            // Experience is applied directly by AddItem and has no inventory transfer.
            if (item.dbObj.ID == "exp") item.SetPar("amount", 0);
        }

        if (!pouch.inventory.Exists(item => item.GetPar("amount") > 0))
            battleLootChest.gameObject.SetActive(false);
        UIfiller.GlobalRefresh();
    }

    private void RemoveBattleLootPouch(int index)
    {
        var pouch = battleGroundLoot[index];
        var state = MainStates.instance;
        if (state != null)
        {
            if (ReferenceEquals(state.curLoot, pouch))
            {
                if (BattleChest != null) BattleChest.SetActive(false);
                state.curLoot = null;
            }
            foreach (var item in pouch.inventory)
                if (ReferenceEquals(item.owner, pouch))
                {
                    pendingBattleLoot.Remove(item);
                    state.all.Remove(item.RID);
                }
        }
        if (pouch.main != null) Destroy(pouch.main);
        battleGroundLoot.RemoveAt(index);
    }

    private void UpdateBattleLootPouches()
    {
        for (int i = battleGroundLoot.Count - 1; i >= 0; i--)
            if (!battleGroundLoot[i].inventory.Exists(item => item.GetPar("amount") > 0))
                RemoveBattleLootPouch(i);
        RestoreChestOrderIfClosed();
    }

    private void ClearBattleLootPouches()
    {
        for (int i = battleGroundLoot.Count - 1; i >= 0; i--)
            RemoveBattleLootPouch(i);
        RestoreChestOrderIfClosed();
    }

    private void RestoreChestOrderIfClosed()
    {
        if (originalChestSiblingIndex < 0) return;
        var chest = BattleChest;
        if (chest != null && chest.activeSelf) return;
        if (chest != null) chest.transform.SetSiblingIndex(originalChestSiblingIndex);
        originalChestSiblingIndex = -1;
    }

    private void RemoveBattleEnemyData(RObj enemy)
    {
        // These objects and their owned skills were created only for this battle entry.
        foreach (var skill in enemy.actSkills) RemoveBattleEnemyData(skill);
        foreach (var passive in enemy.buffs) RemoveBattleEnemyData(passive);
        var state = MainStates.instance;
        if (state == null) return;
        state.awaitUnits.Remove(enemy.RID);
        state.combats.Remove(enemy);
        if (state.allMetas.TryGetValue(enemy.RID, out var meta) && ReferenceEquals(meta, enemy))
            state.allMetas.Remove(enemy.RID);
        if (state.all.TryGetValue(enemy.RID, out var registered) && ReferenceEquals(registered, enemy))
            state.all.Remove(enemy.RID);
        if (state.allMons.TryGetValue(enemy.RID, out var monster) && ReferenceEquals(monster, enemy))
            state.allMons.Remove(enemy.RID);
    }


    private readonly List<BattleHeroBar> battleHeroBars = new List<BattleHeroBar>();
    private readonly List<RectTransform> battleBarSlots = new List<RectTransform>();
    private Camera battleBarsCamera;
    private RObj battleBarCaster;

    public void SetBattleBarCaster(RObj caster) => battleBarCaster = caster;

    private sealed class BattleHeroBar
    {
        public RObj Hero;
        public RectTransform Rect;
        public RectTransform Parent;
        public Canvas Canvas;
        public Slider Hp;
        public Slider Mp;
    }

    private void BindBattleHeroBars()
    {
        battleHeroBars.Clear();
        BindBattleBars("Team", battleInventoryHeroes);
        BindBattleBars("Enemy", battleSpawnedEnemies);
        UpdateBattleHeroBars();
    }

    private void BindBattleBars(string groupName, List<GameObject> units)
    {
        var team = battleUI != null ? battleUI.transform.Find("bars/" + groupName) : null;
        if (team == null)
        {
            Debug.LogWarning($"Cannot bind battle bars: BATTLE/bars/{groupName} is missing.", this);
            return;
        }

        battleBarSlots.Clear();
        for (int i = 0; i < team.childCount; i++)
        {
            var child = team.GetChild(i) as RectTransform;
            if (child != null && child.Find("HpBar") != null && child.Find("MpBar") != null)
                battleBarSlots.Add(child);
        }
        if (battleBarSlots.Count == 0) return;
        Canvas.ForceUpdateCanvases();
        while (battleBarSlots.Count < units.Count)
            battleBarSlots.Add(Instantiate(battleBarSlots[0], team));

        battleBarsCamera = Camera.main;
        for (int i = 0; i < battleBarSlots.Count; i++)
        {
            var rect = battleBarSlots[i];
            // The bars follow projected hero positions instead of the horizontal layout.
            var layout = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            bool used = i < units.Count && units[i] != null;
            var holder = rect.GetComponent<ObjHolder>() ?? rect.gameObject.AddComponent<ObjHolder>();
            holder.noTrack = true;
            holder.obj = used ? units[i].GetComponent<ObjHolder>().obj : null;
            rect.gameObject.SetActive(used);
            if (!used) continue;

            var hp = rect.Find("HpBar").GetComponent<Slider>();
            var mp = rect.Find("MpBar").GetComponent<Slider>();
            if (hp == null || mp == null) continue;
            hp.minValue = mp.minValue = 0;
            hp.maxValue = 1;
            hp.wholeNumbers = false;
            hp.interactable = mp.interactable = false;
            // Disabled Sliders accept values but do not update their fill graphics.
            hp.enabled = mp.enabled = true;
            battleHeroBars.Add(new BattleHeroBar
            {
                Hero = holder.obj, Rect = rect, Parent = rect.parent as RectTransform,
                Canvas = rect.GetComponentInParent<Canvas>(), Hp = hp, Mp = mp
            });
        }
    }

    private void UpdateBattleHeroBars()
    {
        if (battleHeroBars.Count == 0 || battleUI == null || !battleUI.activeInHierarchy) return;
        if (battleBarsCamera == null || !battleBarsCamera.isActiveAndEnabled) battleBarsCamera = Camera.main;
        foreach (var bar in battleHeroBars)
        {
            if (bar.Rect == null) continue;
            bool visible = bar.Hero?.main != null && bar.Hero.main.activeInHierarchy &&
                !ReferenceEquals(bar.Hero, battleBarCaster);
            if (bar.Rect.gameObject.activeSelf != visible) bar.Rect.gameObject.SetActive(visible);
            if (!visible) continue;

            float maxHp = bar.Hero.GetPar("max_health");
            float maxMp = bar.Hero.GetPar("max_mana");
            bar.Hp.SetValueWithoutNotify(maxHp > 0 ? Mathf.Clamp01(bar.Hero.GetPar("health") / maxHp) : 0);
            float manaFraction = maxMp > 0 ? Mathf.Clamp01(bar.Hero.GetPar("mana") / maxMp) : 0;
            // Whole-number mana sliders display complete icons. Keep empty and full distinct.
            float manaValue = manaFraction * bar.Mp.maxValue;
            if (bar.Mp.wholeNumbers && bar.Mp.maxValue > 1 && manaFraction > 0 && manaFraction < 1)
                manaValue = Mathf.Clamp(manaValue, 1, bar.Mp.maxValue - 1);
            bar.Mp.SetValueWithoutNotify(manaValue);
            if (battleBarsCamera == null || bar.Parent == null || bar.Canvas == null) continue;
            var screen = battleBarsCamera.WorldToScreenPoint(bar.Hero.main.transform.position);
            var canvas = bar.Canvas.rootCanvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bar.Parent, screen, uiCamera, out var point))
            {
                var position = bar.Rect.localPosition;
                position.x = point.x;
                bar.Rect.localPosition = position;
            }
        }
    }


    [SerializeField] private Sprite battleShadowSprite;

    private void AddBattleHeroShadow(RObj hero, Transform slot)
    {
        var canvas = hero.visMain.GetComponentInParent<Canvas>();
        var videoImage = hero.visMain.GetComponent<RawImage>();
        if (canvas != null && videoImage != null)
        {
            if (!ResourceHolder.instance.XD.TryGetValue("shadow", out var template) || template == null) return;
            var source = template.GetComponentInChildren<SpriteRenderer>(true);
            if (source == null || source.sprite == null) return;

            var shadow = new GameObject("Foot Shadow", typeof(RectTransform), typeof(Image));
            shadow.layer = videoImage.gameObject.layer;
            var rect = (RectTransform)shadow.transform;
            rect.SetParent(canvas.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            var legs = hero.visMain.transform.Find("legs");
            rect.position = legs != null ? legs.position : hero.main.transform.position;
            var scale = canvas.transform.lossyScale;
            var size = source.sprite.bounds.size * 1.4f;
            rect.sizeDelta = new Vector2(size.x / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
                size.y / Mathf.Max(.0001f, Mathf.Abs(scale.y)));
            var image = shadow.GetComponent<Image>();
            image.sprite = battleShadowSprite != null ? battleShadowSprite : source.sprite;
            rect.localScale = new Vector3(1, .7f, 1);
            image.color = new Color(0, 0, 0, .65f);
            image.raycastTarget = false;
            hero.visuals["shadow"] = shadow;
            return;
        }

        hero.AddViz("shadow");
        if (!hero.HasVis("shadow")) return;
        var placeholder = slot.GetComponent<SpriteRenderer>();
        foreach (var renderer in hero.visuals["shadow"].GetComponentsInChildren<Renderer>(true))
        {
            renderer.sortingLayerID = placeholder != null ? placeholder.sortingLayerID : 0;
            renderer.sortingOrder = (placeholder != null ? placeholder.sortingOrder : 100) - 1;
        }
    }

    private void PrepareBattleHeroCanvas(RObj hero, Transform slot, float heightMultiplier = 1f)
    {
        var image = hero.visMain.GetComponent<RawImage>();
        if (image == null) return;

        var rect = image.rectTransform;
        var placeholder = slot.GetComponent<SpriteRenderer>();
        float targetHeight = placeholder != null && placeholder.sprite != null
            ? placeholder.bounds.size.y : 3.3f;
        float sourceHeight = rect.rect.height * Mathf.Abs(rect.localScale.y);
        var canvasObject = new GameObject("Hero Video Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(hero.main.transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingLayerID = placeholder != null ? placeholder.sortingLayerID : 0;
        canvas.sortingOrder = placeholder != null ? placeholder.sortingOrder : 100;
        var canvasRect = (RectTransform)canvasObject.transform;
        canvasRect.sizeDelta = rect.rect.size;
        canvasRect.localScale = Vector3.one * (targetHeight * heightMultiplier / Mathf.Max(.001f, sourceHeight));
        rect.SetParent(canvasRect, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition3D = Vector3.zero;
        image.raycastTarget = false;

        var legs = rect.Find("legs");
        if (legs != null)
            canvasRect.position += hero.main.transform.position - legs.position;
    }

    private void UpdateMissionMapProgress()
    {
        if (map == null || !map.activeInHierarchy || missionMapExperience == null) return;
        var state = MainStates.instance;
        if (state == null || !state.HasMain()) return;

        var player = state.mainPlayer;
        state.GetMeExpPars(player, out float progress, out float currentExp, out float requiredExp, out _);
        missionMapExperience.SetValueWithoutNotify(progress);
        missionMapLevel.SetText("{0:0}", player.GetPar("level"));
        missionMapExperienceText.SetText("{0:0}/{1:0}", currentExp, requiredExp);
        missionMapSkillRunes.SetText("{0:0}", state.GetItemsCount("skill_rune"));
    }

    private GameObject embarkWarning;
    private TMP_Text embarkWarningDescription;

    public void HandleEmbark()
    {
        var statistics = ModelStatistics.instance;
        if (statistics == null || MainStates.instance?.playerData == null) return;

        if (!TavernDialogue.HasRecruitedCompanion())
        {
            ShowEmbarkWarning("Visit the <color=yellow><b>INN</b></color> and recruit a companion before leaving town.");
            return;
        }

        if (statistics.GetStatValue(DarkQuestList.Purchase, false) < 1)
        {
            ShowEmbarkWarning("Visit the <color=yellow><b>SHOP</b></color> and buy at least one item before leaving town.");
            return;
        }

        if (embarkWarning != null) embarkWarning.SetActive(false);
        Transitioner.instance.Simple(prev, new List<GameObject> { map }, null);
    }

    private void ShowEmbarkWarning(string description)
    {
        if (embarkWarning == null)
        {
            embarkWarning = Instantiate(prisonFeedWarning, managment.transform, false);
            embarkWarning.name = "UI Leave Town Warning";
            var panel = embarkWarning.transform.Find("Image");
            panel.Find("HeaderGlow/head").GetComponent<TMP_Text>().text = "Your party is too weak";
            embarkWarningDescription = panel.Find("Description").GetComponent<TMP_Text>();
            embarkWarningDescription.richText = true;

            var icon = panel.Find("Empty Feeding Bowl").GetComponent<Image>();
            icon.sprite = embarkWarningIcon;
            icon.preserveAspect = true;
            icon.gameObject.SetActive(embarkWarningIcon != null);
        }

        embarkWarningDescription.text = description;
        embarkWarning.transform.SetAsLastSibling();
        embarkWarning.SetActive(true);
    }
    
    public void HandleBack()
    {
        selectedBattleLocation = null;
        infoBattle.SetActive(false);
        Transitioner.instance.Simple(map, null, null);
    }

    public Transform battlePoint;
    public Transform playerPos;
    public Transform basePos;

    public List<GameObject> battleBgs = new List<GameObject>();
    public List<GameObject> deactivateBattle = new List<GameObject>();

    public void SkipTurn()
    {
        MainStates.instance.awaitUnits["second_main"] = 0;
    }

    private void BattleClicked(ArgPass obj)
    {
        MainStates.instance.UI_battleSelect.SetActive(false);
        WaveSpawner.ClearExcept("sword");

        MainStates.instance.lastBattle = obj.what;
        //WaveSpawner.instance.DoSpawnAll(MainStates.instance.lastBattle);

        MainStates.instance.UI_squadList.SetActive(false);


        //mainCamera.GetComponent<CameraFollow>().target = battlePoint;
        MainStates.instance.mainPlayer.ResetCDs();

        //we need to create player clone basically, but with available skills

        var lvl = MainStates.instance.mainPlayer.GetPar("level");
        
        secondMain = new RObj(MainStates.instance.mainPlayer.dbObj.ID, 1, (int)lvl, true, Vector3.zero, true, ItemType.monster, "second_main");
        //man, we need to clone it
        
        MainStates.instance.ApplyPlayerConfigParams(secondMain);
        secondMain.AddViz("shadow");
        secondMain.AddViz("combat#no:1");
        secondMain.AddViz("hp");
        secondMain.AddViz("mana");
        secondMain.AddViz("ward");
        secondMain.AddViz("death");
        

        secondMain.AddViz("coll#scale:0.5");
        secondMain.AddViz("animator#pr:1");
        secondMain.AddViz("drag");

        secondMain.AddViz("flash");
        secondMain.AddViz("dmg_track");

        secondMain.AddViz("buff");

        secondMain.AdjustPosition();
        secondMain.AddMeta("my_side");
        secondMain.AddMeta("sword");

        secondMain.main.transform.position = playerPos.position;
        secondMain.Position = playerPos.position;
        secondMain.AdjustPosition();

        secondMain.actSkills.Clear();
        
        var ff = secondMain.visMain.transform.Find("legs");
        if (ff != null) secondMain.main.transform.position += (secondMain.main.transform.position - ff.position);
        

        for (int i = 0; i < main.inventory.Count; i++)
        {
            if (main.inventory[i].it != ItemType.projectile) continue;
            if (main.inventory[i].GetPar("used_slot") < 0) continue;
            MainStates.instance.AcquireAnySkill(secondMain, main.inventory[i].dbObj.ID);
        }
        
        //for some reason its not ?
        /*
        for (int i = 0; i < main.buffs.Count; i++)
        {
            MainStates.instance.AcquireAnySkill(secondMain, main.buffs[i].dbObj.ID, true);
        }
        */
        
        for (int i = 0; i < main.inventory.Count; i++)
        {
            if (main.inventory[i].it != ItemType.item) continue;
            if (main.inventory[i].GetPar("used_slot") < 0) continue;
            var cc = main.inventory[i].Clone();
            MainStates.instance.Equip(secondMain, cc);
        }
        
        //MainStates.instance.AcquireSkill(secondMain, "basic_melee");

        //?
        var dd = secondMain.main.GetComponentInChildren<XDinvscale>();
        if (dd == null)
            secondMain.SetScale(true);
        
        //place my others ?
        var bb = MainStates.instance.mainPlayer.inventory.FindAll(x => x.it == ItemType.monster && x.GetPar("used_slot") >= 0);

        if (bb.Count > 0)
        {
            var ee = WaveSpawner.instance.DoSpawnAnyPos(new List<Bon> { new Bon { Key = bb[0].dbObj.ID, Value = 1} },
                "player", false, applyExtra: true, overridesViz: MainStates.overridesViz, start: 1);
            
            ee[0].SetScale(true);
            ee[0].visMain.transform.localScale *= 0.5f;
        }

        foreach (var v in secondMain.actSkills)
        {
            v.SetPar("action_req", -1);
        }

        MainStates.instance.UI_unitsPlaced.SetActive(true);

        MainStates.manualDt = true;
        TimeManager.LAST_DT = 1;
        MainStates.summonNextPos = true;
        
        //
        MainStates.instance.awaitUnits.Clear();
        MainStates.instance.awaitUnits.Add("second_main", 1);
        secondMain.main.transform.localScale *= 2;

        //and we do basically start battle
        EventManager.INV("battle_start", null);
        MainStates.instance.UI_skills.SetActive(true);
        
        //we activate other SCENE
        ActivateOtherScene(true);
    }

    public void ActivateOtherScene(bool val)
    {
        mainCamera.gameObject.SetActive(!val);
        otherScene.SetActive(val);
    }


    public void StartGame()
    {
    }

    private void Start()
    {
        var monthlyGift = MonthlyGift.instance;
        if (monthlyGift != null && monthlyGift.gameObject.scene == gameObject.scene)
            monthlyGift.enabled = false;
    }

    private static bool EnsureStarterParty(MainStates state, RObj player, bool loaded)
    {
        const string starterHero = "hero_mage";
        const string initialized = "dark_starter_party_initialized";
        if (player.longPars.ContainsKey(initialized)) return false;

        // Older Dark saves could stop at the last starting skill equip, before the mage was granted.
        if (loaded && (player.dbID != starterHero ||
            !player.inventory.Exists(item => item.dbID == "crit_strike" && item.it == ItemType.projectile)))
            return false;

        // For legacy saves with a party, keep the roster the player already has.
        if (!player.inventory.Exists(item => item.it == ItemType.monster && (loaded || item.dbID == starterHero)))
            state.AddItem(player, starterHero, 1);

        player.SetLongPar(initialized, 1);
        return true;
    }

    private void B(ArgPass obj)
    {
        Debug.Log("haha");
        bool succLoad = false;
        if (MainStates.instance.useSave)
        {
            succLoad = MainStates.instance.Load();
        }
        //
        if (!succLoad)
        {
            main = new RObj("hero_mage", 1, 1, true, spawnPoint.position, true, ItemType.monster, "main_player");
            MainStates.instance.ApplyPlayerConfigParams(main);
        }
        else
        {
            main = MainStates.instance.mainPlayer;
        }

        DoMenu();

        main.AddViz("shadow");
        main.AddViz("combat#no:1");
        main.AddViz("coll#scale:0.5");
        //main.AddViz("select");
        main.AddViz("animator#pr:1");

        main.AdjustPosition();
        main.AddMeta("my_side");
        //
        //main.AddViz("click_move");
        //Camera.main.GetComponent<CameraFollow>().target = main.main.transform;

        //
        var cc = main.main.AddComponent<NavMeshAgent>();
        cc.acceleration = 0;
        main.main.AddComponent<AgentOverride2d>();
        //
        
        
        //equipping basic melee
        if (!succLoad)
        {
            MainStates.instance.AddItems(new List<Bon> { new Bon { Key = "basic_melee", Value = 1 } });
            var skl = main.inventory.Find(x => x.dbObj.ID == "basic_melee");
            MainStates.instance.Equip(main, skl, 50);

            MainStates.instance.AddItems(new List<Bon> { new Bon { Key = "basic_harm", Value = 1 } });
            skl = main.inventory.Find(x => x.dbObj.ID == "basic_harm");
            MainStates.instance.Equip(main, skl, 51);

            MainStates.instance.AddItems(new List<Bon> { new Bon { Key = "crit_strike", Value = 1 } });
            skl = main.inventory.Find(x => x.dbObj.ID == "crit_strike");
            MainStates.instance.Equip(main, skl, 52);
            
        }

        var starterPartyInitialized = EnsureStarterParty(MainStates.instance, main, succLoad);

        //MainStates.instance.AddItems(new List<Bon> { new Bon { Key = "fire_arrow", Value = 1 } });
        //skl = main.inventory.Find(x => x.dbObj.ID == "fire_arrow");
        //MainStates.instance.Equip(main, skl, 52);

        //

        MainStates.instance.UI_skills.SetActive(false);
        foreach (var v in main.actSkills)
        {
            v.SetPar("action_req", 1);
        }

        FunctionTimer.Create(() => { PositionSetter.instance.OpenFog(main.Position); }, 0,
            () => PositionSetter.instance.wallsParsed);

        //params
        MainStates.lootTakeShowReward = true;
        MainStates.disappearLootOnTake = true;
        MainStates.allowAutoIterate = false;
        MainStates.metaCreateLevel = "sword";
        BattleController.reqTag = "sword";
        MainStates.anyPickAdd = new Bon { Key = "exp", Value = 10 };
        MainStates.pickOverHead = true;
        
        MainStates.instance.GrantKillProgressionCurrencies = false;
        XDdeath.contributeEach = true;
        XDdeath.autoAddExp = false;
        XDdeath.fadeAfter = 1;

        XDcombat.oneCast = true;

        Tooltip.noTooltip = false;
        
        UtilsControl.overDrop = 0;

        XDloot.asSingeItem = true;
        //move legnth in turn based games
        MainStates.skillBuyingBuff = false;
        MainStates.maxMove = 1;
        MainStates.overridesViz = new List<(string, string)>
        {
            ("hp", ""), ("buff", ""), ("shadow",""),
            ("drop", ""), ("ward", "d3:0.3"), ("status",""),
            ("select","in_battle:1"), ("dmg_track", "mana:0")
        };
        MainStates.inBattleScale = 2;
        
        Animato.GlobalTm = 0.33f;
        XDloot.doMagnet = true;

        //set all ranges to 100
        foreach (var v in DatabaseAll.instance.skills)
        {
            v.Value.pars["range"] = 100;
        }

        PlacerSystem.instance.onDragEach = (x) => { XDdrag.Boogey(x.main.transform); };

        PlacerSystem.instance.onDragEnded = (x) =>
        {
            //add shit
            x.SetPar("on_field", 1);

            x.AddViz("hp#notext:1");
            x.AddViz("coll");
            x.AddViz("dmg_track");
            x.AddViz("death");
            x.AddViz("combat");
            x.AddViz("animator#pr:1");

            foreach (var v in x.actSkills)
            {
                v.SetPar("action_req", -1);
            }

            if (x.dbObj.dynamic != "")
            {
                x.AddViz("timer");
                var g = x.main.GetComponentInChildren<Xdtimer>();
                g.onEnd = () => { x.AddViz("select"); };
            }

            x.AddMeta(MainStates.metaCreateLevel);
        };
        //
        
        ModelStatistics.instance.SetStatValue("unlocked_hero_warrior", 1);
        ModelStatistics.instance.SetStatValue("unlocked_hero_thief", 1);
        ModelStatistics.instance.SetStatValue("unlocked_hero_mage", 1);
        if (!succLoad)
            ModelStatistics.instance.SetStatValueStr("current_class", "hero_warrior");
        
        //pet time
        var main_pet = new RObj("empty", 1, 1, true, Vector3.zero, true, ItemType.monster, "main_pet");
        main_pet.AddViz("pet");

        XDdmgTrack.scaleMult = 0.3f;

        bool recruitedQuestCompleted = TavernDialogue.HasRecruitedCompanion() &&
                                       DarkQuestList.Complete(DarkQuestList.Recruit);
        if (starterPartyInitialized || recruitedQuestCompleted)
        {
            MainStates.instance.Save();
            PlayerPrefs.Save();
        }
    }

    public void BattleEnded(ArgPass obj)
    {
        if (DungeonController.instance.inDungeon) return;
        var d1 = MainStates.instance.lastBattleTrigger.GetComponent<ObjHolder>().obj;
        
        //MainStates.instance.HandleMonsterKilled(d1);
        
        MainStates.instance.UI_win.GetComponent<ObjHolder>().obj = d1;
        
        MainStates.instance.inBattle = false;
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }
        MainStates.instance.Save();
    }

    public void HandleAutomove()
    {
        if (AlwaysMove && !battleDefeatPending && battleEnemyEntrance == null && !stageCombatActive && !stageCombatPending && MainStates.instance?.inBattle != true)
        {
            if (main.main.name.IndexOf("_move") < 0)
            {
                moveSkill.onClick.Invoke();
            }
        }
    }

    Coroutine coroutine;

    private void Update()
    {
        HandlePrisonMovement();
        HandleBattleMovement();
        HandleAutomove();
        UpdateBattleLootPouches();


        /*
        if (Input.GetKeyDown("i"))
        {
            var u0 = MainStates.instance.UI_inventory.activeSelf;
            var u1 = MainStates.instance.UI_charEq.activeSelf;

            MainStates.instance.UI_inventory.SetActive(!u0);
            MainStates.instance.UI_charEq.SetActive(!u1);
        }

        if (Input.GetKeyDown("j"))
        {
            var u0 = MainStates.instance.UI_skillsAssign.activeSelf;

            MainStates.instance.UI_skillsAssign.SetActive(!u0);
        }

        if (Input.GetKeyDown("h"))
        {
            var rr = ResourceHolder.instance.skillsWorld["whirl"];
            var go = Instantiate(rr, MainStates.instance.mainPlayer.main.transform);
        }
        
        if (Input.GetKeyDown("g"))
        {
            MainStates.instance.AddItems(new List<Bon>{new Bon{Key = "exp", Value = 200}});
            for (int i = 0; i < 10; i++)
            {
                MainStates.instance.AddItems(new List<Bon>{new Bon{Key = "sword", Value = 1}});
            }
        }
        */

        if ((stageCombatActive || battleEnemyEntrance != null) && (battleUI == null || !battleUI.activeInHierarchy ||
            heroes == null || !heroes.activeInHierarchy)) StopStageCombat();
        if (stageCombatPending)
        {
            if (battleTutorial != null && (battleTutorial.activeInHierarchy ||
                (nextBattleEncounter == 1 && battleAmbushBanner != null && battleAmbushBanner.isActiveAndEnabled))) return;
            if (!StageCombatReady()) return;
            stageCombatPending = false;
        }
        CheckStageCombatOutcome();
        if (MainStates.instance.inBattle)
        {
            if (!MainStates.instance.InIteration)
            {
                coroutine = StartCoroutine(MainStates.instance.OneIteration(tm: 0, metaContain: "sword", awaitUnits: true));
            }
        }
        else
        {
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
                coroutine = null;
            }
        }
    }
}
