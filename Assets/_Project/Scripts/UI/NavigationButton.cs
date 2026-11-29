using UnityEngine;
using UnityEngine.UI;
namespace FitQuest { public class NavigationButton : MonoBehaviour {
 public GameView View; public GameController Controller; public string Action;
 private void OnEnable()=>GetComponent<Button>().onClick.AddListener(Click);
 private void OnDisable()=>GetComponent<Button>().onClick.RemoveListener(Click);
 private void Click(){if(!Controller.Ready)return;switch(Action){case "SET":View.Settings();break;case "SYNC":Controller.SyncHealth();break;case "MOCK +1,000 STEPS":Controller.AddMockSteps();break;default:View.Select(Action);break;}}
} }
