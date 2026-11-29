using UnityEngine;
namespace FitQuest { public class EditorOnlyControl : MonoBehaviour { private void Awake(){gameObject.SetActive(SimulationMode.Enabled);} } }
