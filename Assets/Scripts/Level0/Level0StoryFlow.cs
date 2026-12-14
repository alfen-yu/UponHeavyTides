using System.Collections.Generic;
using UnityEngine;
using UponHeavyTides.AI;
using UponHeavyTides.Interaction;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level0
{
    public class Level0StoryFlow : MonoBehaviour
    {
        public static Level0StoryFlow Instance { get; private set; }

        public enum StoryStage
        {
            FindCrab,
            LeadingToTurtle,
            TalkToTurtle,
            ExplorationTutorial,
            SeekFish,
            ShiftBoulderToGate,
            Completed
        }

        [Header("Current Progress")]
        [SerializeField] private StoryStage currentStage = StoryStage.FindCrab;

        [Header("Scene References")]
        [SerializeField] private Companion crabCompanion;
        [SerializeField] private DialogueTrigger crabDialogue;
        [SerializeField] private DialogueTrigger turtleDialogue;
        [SerializeField] private DialogueTrigger fishDialogue;
        [SerializeField] private Transform playerTransform;

        private GameObject boulderObj;

        public StoryStage CurrentStage => currentStage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            FindSceneReferences();
            ConfigureStoryTriggers();

            if (currentStage == StoryStage.FindCrab)
            {
                if (Level0Controller.Instance != null)
                {
                    Level0Controller.Instance.UpdateObjective("Awakening: Talk to the nervous crab sheltering behind the rock.");
                }
                if (crabCompanion != null)
                {
                    crabCompanion.SetWaiting(true);
                }

                if (crabDialogue != null)
                {
                    ObjectiveMarker.Attach(crabDialogue.gameObject, new Vector3(0f, 1.4f, 0f), new Color(1f, 0.75f, 0.2f), "CRAB");
                }
            }
        }

        public void FindSceneReferences()
        {
            if (playerTransform == null && PlayerMovement.Instance != null)
            {
                playerTransform = PlayerMovement.Instance.transform;
            }

            if (crabCompanion == null || crabDialogue == null)
            {
                var crabObj = GameObject.Find("Crab");
                if (crabObj != null)
                {
                    crabCompanion = crabObj.GetComponent<Companion>();
                    crabDialogue = crabObj.GetComponent<DialogueTrigger>();
                }
            }

            if (turtleDialogue == null)
            {
                var turtleObj = GameObject.Find("ElderSeaTurtle") ?? GameObject.Find("Elder_Sea_Turtle");
                if (turtleObj != null)
                {
                    turtleDialogue = turtleObj.GetComponent<DialogueTrigger>();
                }
            }

            if (fishDialogue == null)
            {
                var fishObj = GameObject.Find("SchoolOfFish") ?? GameObject.Find("School_Of_Fish_NPC");
                if (fishObj != null)
                {
                    fishDialogue = fishObj.GetComponent<DialogueTrigger>();
                }
            }

            if (boulderObj == null)
            {
                boulderObj = GameObject.Find("FinalBoulder") ?? GameObject.Find("Final_Trial_Boulder") ?? GameObject.Find("Pushable_BoulderGate");
            }
        }

        public void ConfigureStoryTriggers()
        {
            if (crabDialogue != null)
            {
                crabDialogue.triggerOnlyOnce = true;
                crabDialogue.triggerOnEnter = false;
                crabDialogue.interactRadius = 4.5f;
                crabDialogue.ClearLines();
                crabDialogue.AddLine("Crab Companion", "P-psst! Over here! A traveler from the surface!", new Color(1f, 0.65f, 0.3f));
                crabDialogue.AddLine("Crab Companion", "A deep-sea monster is draining our ocean's light. Follow me to the Elder Sea Turtle!", new Color(1f, 0.65f, 0.3f));

                crabDialogue.onFinishedCallback = OnCrabIntroFinished;
                crabDialogue.onDialogueFinished.RemoveAllListeners();
                crabDialogue.onDialogueFinished.AddListener(OnCrabIntroFinished);
            }

            if (turtleDialogue != null)
            {
                turtleDialogue.triggerOnlyOnce = true;
                turtleDialogue.triggerOnEnter = false;
                turtleDialogue.interactRadius = 6.0f;
                turtleDialogue.ClearLines();
                turtleDialogue.AddLine("Elder Sea Turtle", "Welcome, traveler. A colossal beast in the trenches is draining the life and light from our reefs.", new Color(0.35f, 0.85f, 0.75f));
                turtleDialogue.AddLine("Elder Sea Turtle", "This young crab will be your guide. Gather the 6 glowing Shallows Relics scattered across the reefs.", new Color(0.35f, 0.85f, 0.75f));
                turtleDialogue.AddLine("Crab Companion", "Once we have all 6 relics, we'll meet the School of Fish near the trench gate!", new Color(1f, 0.65f, 0.3f));

                turtleDialogue.onFinishedCallback = OnTurtleDialogueFinished;
                turtleDialogue.onDialogueFinished.RemoveAllListeners();
                turtleDialogue.onDialogueFinished.AddListener(OnTurtleDialogueFinished);
                turtleDialogue.enabled = false;
            }

            if (fishDialogue != null)
            {
                fishDialogue.triggerOnlyOnce = true;
                fishDialogue.triggerOnEnter = true;
                fishDialogue.interactRadius = 5.0f;
                fishDialogue.ClearLines();
                fishDialogue.AddLine("School of Fish", "You brought all 6 Shallows Relics! The ancient gate ahead is blocked by a heavy boulder.", new Color(0.4f, 0.85f, 1f));
                fishDialogue.AddLine("School of Fish", "Walk directly into the boulder to push it aside and uncover the monster's mark!", new Color(0.4f, 0.85f, 1f));

                fishDialogue.onFinishedCallback = OnFishDialogueFinished;
                fishDialogue.onDialogueFinished.RemoveAllListeners();
                fishDialogue.onDialogueFinished.AddListener(OnFishDialogueFinished);
                fishDialogue.enabled = false;
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                if (PlayerMovement.Instance != null)
                {
                    playerTransform = PlayerMovement.Instance.transform;
                }
                else return;
            }

            if (currentStage == StoryStage.SeekFish && fishDialogue != null)
            {
                float distToFish = Vector3.Distance(playerTransform.position, fishDialogue.transform.position);
                if (distToFish <= fishDialogue.interactRadius)
                {
                    if (DialogueManager.Instance != null && !DialogueManager.Instance.IsDialogueActive)
                    {
                        fishDialogue.TriggerDialogue();
                    }
                }
            }
        }

        public void OnCrabIntroFinished()
        {
            currentStage = StoryStage.LeadingToTurtle;
            if (crabDialogue != null)
            {
                ObjectiveMarker.Remove(crabDialogue.gameObject);
                crabDialogue.enabled = false;
            }

            if (turtleDialogue != null)
            {
                turtleDialogue.enabled = true;
                ObjectiveMarker.Attach(turtleDialogue.gameObject, new Vector3(0f, 2.5f, 0f), new Color(0.35f, 0.85f, 0.75f), "ELDER TURTLE");
            }

            if (crabCompanion != null)
            {
                crabCompanion.LeadTowards(new Vector3(-1.2f, 0.4f, -13.5f), () =>
                {
                    currentStage = StoryStage.TalkToTurtle;
                    if (Level0Controller.Instance != null)
                    {
                        Level0Controller.Instance.UpdateObjective("Speak with the Elder Sea Turtle at the sanctuary.");
                    }
                });
            }

            if (Level0Controller.Instance != null)
            {
                Level0Controller.Instance.UpdateObjective("Follow the Crab Companion to the Elder Sea Turtle sanctuary.");
            }
        }

        public void OnTurtleDialogueFinished()
        {
            currentStage = StoryStage.ExplorationTutorial;
            if (turtleDialogue != null)
            {
                ObjectiveMarker.Remove(turtleDialogue.gameObject);
                turtleDialogue.enabled = false;
            }

            ControlsHUD.Instance?.HideAfterTutorial();

            if (crabCompanion != null)
            {
                crabCompanion.FollowPlayer();
            }

            if (Level0Controller.Instance != null)
            {
                Level0Controller.Instance.OnElderTurtleMet();
            }
        }

        public void OnAllCollectiblesGathered()
        {
            currentStage = StoryStage.SeekFish;

            if (fishDialogue != null)
            {
                fishDialogue.enabled = true;
                ObjectiveMarker.Attach(fishDialogue.gameObject, new Vector3(0f, 2.0f, 0f), new Color(0.4f, 0.85f, 1f), "FISH SCHOOL");
            }
        }

        public void OnFishDialogueFinished()
        {
            currentStage = StoryStage.ShiftBoulderToGate;
            if (fishDialogue != null)
            {
                ObjectiveMarker.Remove(fishDialogue.gameObject);
                fishDialogue.enabled = false;
            }

            if (boulderObj == null)
            {
                boulderObj = GameObject.Find("FinalBoulder") ?? GameObject.Find("Final_Trial_Boulder") ?? GameObject.Find("Pushable_BoulderGate");
            }
            if (boulderObj != null)
            {
                ObjectiveMarker.Attach(boulderObj, new Vector3(0f, 2.8f, 0f), new Color(1f, 0.85f, 0.2f), "BOULDER GATE");
            }

            if (Level0Controller.Instance != null)
            {
                Level0Controller.Instance.UpdateObjective("Investigate the trench gateway and push the heavy boulder aside to reveal the clue.");
            }
        }

        public void OnClueRevealed()
        {
            currentStage = StoryStage.Completed;

            if (boulderObj != null)
            {
                ObjectiveMarker.Remove(boulderObj);
            }

            UponHeavyTides.Interaction.ScenePortalTunnel.UnlockAllInScene();
            if (Level0Controller.Instance != null)
            {
                Level0Controller.Instance.UpdateObjective("Level Complete! Enter the glowing tunnel to reach the Kelp Maze.");
            }
        }
    }
}
