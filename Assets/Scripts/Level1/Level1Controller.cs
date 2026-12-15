using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UponHeavyTides.AI;
using UponHeavyTides.Interaction;
using UponHeavyTides.Level0;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level1
{
    public class Level1Controller : MonoBehaviour
    {
        public static Level1Controller Instance { get; private set; }

        public enum Level1Stage
        {
            MeetHermitCrab,
            InfiltrateMaze,
            ObjectivesActive,
            ReturnToHermitCrab,
            LevelComplete
        }

        [Header("State")]
        [SerializeField] private Level1Stage currentStage = Level1Stage.MeetHermitCrab;
        [SerializeField] private bool hasFoundShell = false;
        [SerializeField] private bool hasDiscoveredClue = false;
        [SerializeField] private bool hasReturnedShell = false;

        [Header("Scene References")]
        [SerializeField] private DialogueTrigger hermitDialogue;
        [SerializeField] private Transform hermitCrabObj;
        [SerializeField] private GameObject restoredShellOnHermit;
        [SerializeField] private GameObject goldenShellInMaze;
        [SerializeField] private GameObject clueTabletObj;

        [Header("Notebook")]
        [SerializeField] private UponHeavyTides.Notebook.Clue eyesClue;
        [SerializeField] private UponHeavyTides.Notebook.Clue habitatClue;

        [Header("Maze Entry / Exit")]
        [SerializeField] private Vector3 mazeRespawnPosition = new Vector3(-20f, 1f, -22f);
        [SerializeField] private Vector3 mazeEntranceArchway = new Vector3(-20f, 2.5f, -19.5f);

        [Header("UI References (Pre-existing Scene Canvas)")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private TextMeshProUGUI objectiveText;
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private TextMeshProUGUI popupTitle;
        [SerializeField] private TextMeshProUGUI popupBody;

        private float lastCaughtTime = -10f;
        private float levelStartTime;
        private int catchCounter = 0;
        private bool hasEnteredMaze = false;
        private bool isInsideMaze = false;
        private bool hasExitedMazeWithObjectives = false;

        public Level1Stage CurrentStage => currentStage;
        public bool HasFoundShell => hasFoundShell;
        public bool HasDiscoveredClue => hasDiscoveredClue;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureHUD();
            ResetLevelState();
        }

        private void Start()
        {
            ResetLevelState();
            FindSceneReferences();
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayCalmMusic();
            UpdateObjective("Sanctuary: Speak with the Hermit Crab across the sands.");

            if (hermitCrabObj != null)
            {
                ObjectiveMarker.Attach(hermitCrabObj.gameObject, new Vector3(0f, 1.5f, 0f), new Color(1f, 0.75f, 0.2f), "HERMIT CRAB");
            }
        }

        public void ResetLevelState()
        {
            currentStage = Level1Stage.MeetHermitCrab;
            hasFoundShell = false;
            hasDiscoveredClue = false;
            hasReturnedShell = false;
            hasEnteredMaze = false;
            isInsideMaze = false;
            hasExitedMazeWithObjectives = false;
            lastCaughtTime = -10f;
            levelStartTime = Time.time;
            catchCounter = 0;
            if (popupPanel != null) popupPanel.SetActive(false);
        }

        public void FindSceneReferences()
        {
            if (hermitCrabObj == null)
            {
                var h = GameObject.Find("HermitCrab") ?? GameObject.Find("HermitCrab_Ailing_NPC");
                if (h != null) hermitCrabObj = h.transform;
            }

            if (goldenShellInMaze == null)
            {
                var shellObj = GameObject.Find("GoldenShell") ?? GameObject.Find("Hermit_Golden_Shell");
                if (shellObj != null) goldenShellInMaze = shellObj;
                else
                {
                    var chamber = GameObject.Find("LostGoldenShellObjective") ?? GameObject.Find("Objective_LostGoldenShell");
                    if (chamber != null)
                    {
                        var t = chamber.transform.Find("GoldenShell") ?? chamber.transform.Find("Hermit_Golden_Shell");
                        if (t != null) goldenShellInMaze = t.gameObject;
                    }
                }
            }

            if (clueTabletObj == null)
            {
                clueTabletObj = GameObject.Find("ClueTablet") ?? GameObject.Find("Clue_Tablet") ?? GameObject.Find("AltarClue");
            }

            if (hermitDialogue == null && hermitCrabObj != null)
            {
                hermitDialogue = hermitCrabObj.GetComponent<DialogueTrigger>();
                if (hermitDialogue != null)
                {
                    hermitDialogue.triggerOnlyOnce = true;
                    hermitDialogue.triggerOnEnter = true;
                    hermitDialogue.interactRadius = 4.5f;
                    hermitDialogue.ClearLines();
                    hermitDialogue.AddLine("Hermit Crab", "Help! Barracudas ambushed me and dragged my golden shell into the kelp maze to the north!", new Color(1f, 0.55f, 0.3f));
                    hermitDialogue.AddLine("Hermit Crab", "Enter through the glowing left archway, and hide inside the glowing kelp groves whenever barracudas swim near!", new Color(1f, 0.55f, 0.3f));
                    hermitDialogue.AddLine("Crab Companion", "We'll sneak in, recover your shell and the monster clue, and bring your armor right back!", new Color(1f, 0.75f, 0.3f));

                    hermitDialogue.onFinishedCallback = OnHermitCrabInitialSpokenTo;
                }
            }
        }

        private void Update()
        {
            Transform playerT = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : null;
            if (playerT == null) return;

            if (currentStage == Level1Stage.InfiltrateMaze && !hasEnteredMaze)
            {
                float distToArchway = Vector3.Distance(playerT.position, mazeEntranceArchway);
                if (distToArchway <= 4.0f || playerT.position.z > -18.0f)
                {
                    OnPlayerEnteredMaze();
                }
            }

            if (hasEnteredMaze && !hasReturnedShell)
            {
                if (!isInsideMaze && playerT.position.z > -18.0f)
                {
                    isInsideMaze = true;
                    UponHeavyTides.Core.GameAudioManager.Instance?.PlaySuspenseMusic();
                }
                else if (isInsideMaze && playerT.position.z <= -19.5f)
                {
                    isInsideMaze = false;
                    UponHeavyTides.Core.GameAudioManager.Instance?.PlayCalmMusic();

                    if (hasFoundShell && hasDiscoveredClue && !hasExitedMazeWithObjectives)
                    {
                        OnExitedMazeWithBothObjectives();
                    }
                }
            }

            if (!hasReturnedShell && hermitCrabObj != null)
            {
                Vector3 toPlayer = playerT.position - hermitCrabObj.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized);
                    hermitCrabObj.rotation = Quaternion.Slerp(hermitCrabObj.rotation, targetRot, 5f * Time.deltaTime);
                }
            }

            if (hasFoundShell && hasDiscoveredClue && !hasReturnedShell && hermitCrabObj != null)
            {
                float dist = Vector3.Distance(playerT.position, hermitCrabObj.position);
                if (dist <= 4.5f && DialogueManager.Instance != null && !DialogueManager.Instance.IsDialogueActive)
                {
                    ReturnShellToHermitCrab();
                }
            }

            if (hasReturnedShell)
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
                {
                    return;
                }

                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    UpdateObjective("<color=#00FFCC>Objective Complete</color>");
                }
            }
        }

        public void UpdateObjective(string text)
        {
            if (objectiveText != null)
            {
                objectiveText.text = $"<color=#00FFCC>[OBJECTIVE]</color> {text}";
            }
        }

        public void OnHermitCrabInitialSpokenTo()
        {
            if (currentStage == Level1Stage.MeetHermitCrab)
            {
                currentStage = Level1Stage.InfiltrateMaze;
                UpdateObjective("Enter the left archway. Hide in the glowing kelp groves to evade barracudas!");

                if (hermitCrabObj != null)
                {
                    ObjectiveMarker.Remove(hermitCrabObj.gameObject);
                }

                ObjectiveMarker.CreateWorldMarker("MazeEntrance", mazeEntranceArchway, new Color(0.2f, 0.9f, 0.8f), "MAZE ENTRANCE");
            }
        }

        private void OnPlayerEnteredMaze()
        {
            hasEnteredMaze = true;
            isInsideMaze = true;
            currentStage = Level1Stage.ObjectivesActive;
            ObjectiveMarker.RemoveWorldMarker("MazeEntrance");
            UponHeavyTides.Core.GameAudioManager.Instance?.PlaySuspenseMusic();

            if (goldenShellInMaze != null && !hasFoundShell)
            {
                ObjectiveMarker.Attach(goldenShellInMaze, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.85f, 0.2f), "GOLDEN SHELL");
            }

            if (clueTabletObj != null && !hasDiscoveredClue)
            {
                ObjectiveMarker.Attach(clueTabletObj, new Vector3(0f, 1.8f, 0f), new Color(0.2f, 0.9f, 1f), "CLUE TABLET");
            }

            UpdateObjective("Hide in the glowing kelp groves to evade barracudas! Collect the Golden Shell and Clue Tablet.");
        }

        private void OnExitedMazeWithBothObjectives()
        {
            hasExitedMazeWithObjectives = true;
            currentStage = Level1Stage.ReturnToHermitCrab;
            ObjectiveMarker.RemoveWorldMarker("MazeExit");

            if (hermitCrabObj != null)
            {
                ObjectiveMarker.Attach(hermitCrabObj.gameObject, new Vector3(0f, 1.5f, 0f), new Color(1f, 0.75f, 0.2f), "HERMIT CRAB");
            }

            UpdateObjective("Return the Golden Shell to the Hermit Crab!");
        }

        public void OnPlayerCaughtByBarracuda()
        {
            if (Time.time < lastCaughtTime + 2.0f) return;
            lastCaughtTime = Time.time;

            catchCounter++;
            UGS_Analytics.RecordPlayerCaught(catchCounter);

            if (PlayerMovement.Instance != null)
            {
                var cc = PlayerMovement.Instance.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                PlayerMovement.Instance.transform.position = mazeRespawnPosition;
                if (cc != null) cc.enabled = true;
            }

            var crab = GameObject.Find("Crab");
            if (crab != null)
            {
                Vector3 crabPos = mazeRespawnPosition + new Vector3(-2f, -0.6f, 0f);
                var agent = crab.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
                {
                    agent.Warp(crabPos);
                }
                else
                {
                    crab.transform.position = crabPos;
                }
            }

            var barracudas = Object.FindObjectsByType<BarracudaAI>(FindObjectsSortMode.None);
            foreach (var b in barracudas)
            {
                if (b != null) b.ResetToPatrol();
            }

            isInsideMaze = false;
            hasExitedMazeWithObjectives = false;
            ObjectiveMarker.RemoveWorldMarker("MazeExit");
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayCalmMusic();

            bool droppedShell = false;
            if (hasFoundShell && !hasReturnedShell)
            {
                hasFoundShell = false;
                droppedShell = true;

                if (hermitCrabObj != null)
                {
                    ObjectiveMarker.Remove(hermitCrabObj.gameObject);
                }

                if (goldenShellInMaze == null)
                {
                    FindSceneReferences();
                }
                if (goldenShellInMaze != null)
                {
                    goldenShellInMaze.SetActive(true);
                    var trig = goldenShellInMaze.GetComponent<Level1ObjectiveTrigger>();
                    if (trig != null) trig.ResetTrigger();

                    ObjectiveMarker.Attach(goldenShellInMaze, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.85f, 0.2f), "GOLDEN SHELL");
                }
            }

            if (DialogueManager.Instance != null)
            {
                if (droppedShell)
                {
                    DialogueManager.Instance.StartDialogue(
                        "The barracuda knocked the Golden Shell back to the pedestal! Duck into the glowing kelp groves to hide and try again.",
                        "Crab Companion"
                    );
                }
                else
                {
                    DialogueManager.Instance.StartDialogue(
                        "A barracuda spotted us! Sneak back through the left archway and hide in the glowing kelp groves when they swim near.",
                        "Crab Companion"
                    );
                }
            }

            if (droppedShell)
            {
                currentStage = Level1Stage.ObjectivesActive;
                UpdateObjective("Shell Lost! Hide in glowing kelp groves and retrieve the Golden Shell again.");
            }
            else
            {
                UpdateObjective("Hide in glowing kelp groves to evade barracudas! Enter through the left archway.");
            }
        }

        public void OnGoldenShellCollected()
        {
            if (hasFoundShell) return;
            hasFoundShell = true;
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayCollectSFX();

            if (goldenShellInMaze != null)
            {
                ObjectiveMarker.Remove(goldenShellInMaze);
            }

            if (hasDiscoveredClue)
            {
                ObjectiveMarker.CreateWorldMarker("MazeExit", mazeEntranceArchway, new Color(0.2f, 1f, 0.7f), "MAZE EXIT");
                UpdateObjective("Both Objectives Complete! Head to the glowing Maze Exit archway.");
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.StartDialogue(
                        "Got the Golden Shell! We have both the shell and the clue - let's head out the maze exit to the Hermit Crab!",
                        "Crab Companion"
                    );
                }
            }
            else
            {
                currentStage = Level1Stage.ObjectivesActive;
                UpdateObjective("Golden Shell Retrieved! Hide in glowing groves and find the Clue Tablet to the north.");
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.StartDialogue(
                        "Got the Golden Shell! Now head north to inspect the monster clue at the altar.",
                        "Crab Companion"
                    );
                }
            }
        }

        public void OnClueTabletDiscovered()
        {
            if (hasDiscoveredClue) return;
            hasDiscoveredClue = true;
            UponHeavyTides.Core.GameEvents.RaiseClueCollected(eyesClue);
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayClueRevealSFX();

            if (clueTabletObj != null)
            {
                ObjectiveMarker.Remove(clueTabletObj);
            }

            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }

            if (hasFoundShell)
            {
                ObjectiveMarker.CreateWorldMarker("MazeExit", mazeEntranceArchway, new Color(0.2f, 1f, 0.7f), "MAZE EXIT");
                UpdateObjective("<color=#00FFCC>Clue Recorded!</color> Head to the glowing Maze Exit archway.");
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.StartDialogue(
                        "Clue recorded! We already have the shell - let's exit the maze and return it to the Hermit Crab!",
                        "Crab Companion"
                    );
                }
            }
            else
            {
                currentStage = Level1Stage.ObjectivesActive;
                UpdateObjective("<color=#00FFCC>Clue Recorded!</color> Hide in glowing groves and retrieve the Golden Shell.");
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.StartDialogue(
                        "Look at that carved mark - the monster has a colossal sucker that is lined with swiveling hooks! Check your notebook!",
                        "Crab Companion"
                    );
                }
            }
        }

        private void ReturnShellToHermitCrab()
        {
            hasReturnedShell = true;
            UponHeavyTides.Core.GameEvents.RaiseClueCollected(habitatClue);
            currentStage = Level1Stage.LevelComplete;
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayShellReturnSFX();
            UponHeavyTides.Core.GameState.HasHelpedHermitCrab = true;
            UponHeavyTides.Core.GameState.HasShellShield = true;

            if (hermitCrabObj != null)
            {
                ObjectiveMarker.Remove(hermitCrabObj.gameObject);
            }

            float duration = Time.time - levelStartTime;
            UGS_Analytics.RecordTimeToCompletion(duration);

            if (restoredShellOnHermit != null)
            {
                restoredShellOnHermit.SetActive(true);
            }

            UpdateObjective("<color=#00FFCC>Objective Complete</color>");

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.55f, 0.3f),
                        text = "My golden shell! You survived the maze and brought it back!"
                    },
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.55f, 0.3f),
                        text = "Thank you, friends! Word of advice: the entity that haunts us lives in deep, cold water and ambushes its prey from the dark."
                    }
                }, () =>
                {
                    if (hermitCrabObj != null)
                    {
                        foreach (var col in hermitCrabObj.GetComponentsInChildren<Collider>(true))
                        {
                            col.isTrigger = true;
                        }
                        var comp = hermitCrabObj.GetComponent<UponHeavyTides.AI.Companion>() ??
                                   hermitCrabObj.gameObject.AddComponent<UponHeavyTides.AI.Companion>();
                        comp.FollowPlayer();
                    }
                    UponHeavyTides.Interaction.ScenePortalTunnel.UnlockAllInScene();
                    UpdateObjective("<color=#00FFCC>Objective Complete!</color> Enter the glowing tunnel to reach the Coral Reef.");
                });
            }
        }

        private void EnsureHUD()
        {
            if (objectiveText != null) return;

            Canvas existingCanvas = FindFirstObjectByType<Canvas>();
            if (existingCanvas != null)
            {
                hudCanvas = existingCanvas;
                var tmpTexts = existingCanvas.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in tmpTexts)
                {
                    if (t.name.Contains("Objective") && objectiveText == null)
                    {
                        objectiveText = t;
                        return;
                    }
                }
            }

            GameObject hudCanvasObj = new GameObject("Level1_HUD_Canvas");
            hudCanvasObj.transform.SetParent(transform);
            hudCanvas = hudCanvasObj.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 50;

            var scaler = hudCanvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            hudCanvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            GameObject bannerObj = new GameObject("ObjectiveBanner");
            bannerObj.transform.SetParent(hudCanvasObj.transform, false);
            RectTransform bannerRect = bannerObj.AddComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.15f, 0.90f);
            bannerRect.anchorMax = new Vector2(0.85f, 0.97f);
            bannerRect.offsetMin = Vector2.zero;
            bannerRect.offsetMax = Vector2.zero;

            var bannerImg = bannerObj.AddComponent<UnityEngine.UI.Image>();
            bannerImg.color = new Color(0.04f, 0.16f, 0.14f, 0.88f);

            GameObject objTextObj = new GameObject("ObjectiveText");
            objTextObj.transform.SetParent(bannerObj.transform, false);
            RectTransform textRect = objTextObj.AddComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.02f, 0f);
            textRect.anchorMax = new Vector2(0.98f, 1f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            objectiveText = objTextObj.AddComponent<TextMeshProUGUI>();
            objectiveText.fontSize = 20;
            objectiveText.fontStyle = FontStyles.Bold;
            objectiveText.color = Color.white;
            objectiveText.alignment = TextAlignmentOptions.Center;
        }
    }
}
