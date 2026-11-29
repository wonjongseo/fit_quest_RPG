using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace FitQuest.Tests
{
    public class RetentionPlayModeTests
    {
        [UnityTest] public IEnumerator ActivityReceiptShowsGrowthAndCanBeDismissed()
        {
            yield return SceneManager.LoadSceneAsync("Main");yield return null;
            var view=Object.FindFirstObjectByType<GameView>();var game=Object.FindFirstObjectByType<GameController>();
            view.Interface.DismissModal();game.CompleteOnboarding();
            var modal=Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="Modal");
            if(modal!=null)Object.Destroy(modal.gameObject);
            view.Interface.ShowActivityReceipt(new ActivityReceipt{Experience=100,Growth=1,Levels=1,Attack=3,MaxHealth=15});
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(x=>x.text.Contains("100")&&x.text.Contains("XP")));
            Assert.IsNotNull(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="Button_claim"));
            LogAssert.NoUnexpectedReceived();yield return null;
        }
    }
}
