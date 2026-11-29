using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace FitQuest
{
    public class GameView : MonoBehaviour
    {
        public GameController Controller;
        public Text Header,Summary,Details,DamageText;
        public Image ExperienceBar,PlayerHealthBar,MonsterHealthBar;
        public RectTransform Hero,Enemy;
        public RectTransform Combatants;
        public RectTransform WorldBackground;
        public Image ImpactFlash;
        public AdventureUI Interface {get;private set;}
        private LanguageSettingsPanel settingsPanel;
        private float hitClock,enemyHitClock,heroAttackClock,enemyAttackClock,dodgeClock,shakeClock,shakeStrength,flashClock,defeatClock;
        private bool enemyHeavyAttack;
        private RectTransform animatedHero,animatedEnemy;
        private Vector2 heroHome,enemyHome;
        private Vector2 heroPosition=new Vector2(.34f,.46f),heroTarget=new Vector2(.34f,.46f),enemyPosition=new Vector2(.58f,.47f),enemyTarget=new Vector2(.58f,.47f);
        private float enemyRetargetClock,dashClock;
        private Vector2 dashDirection;
        private Vector3 heroScale,enemyScale;
        private Color flashColor;
        private sealed class ImpactParticle
        {
            public RectTransform Rect;public Image Image;public Vector2 Direction;public float Age;public float Duration;public float Speed;
        }
        private readonly List<ImpactParticle> particles=new List<ImpactParticle>();
        private int previousLevel;
        private AudioSource sound;private AudioClip attackSound,rewardSound;
        private void OnEnable()
        {
            if(Controller==null)return;
            Interface=new AdventureUI(this);
            if(!Controller.Ready){Interface.ShowFatalError();return;}
            if(Controller.Ready)
            {
                var receipt=Controller.TakeActivityReceipt();if(receipt!=null&&receipt.Experience>0)Interface.ShowActivityReceipt(receipt);
                Controller.Battle.PlayerDefeated+=PlayerDefeated;Controller.Battle.Hit+=ShowHit;Controller.Battle.Defeated+=Defeated;Controller.Battle.AttackStarted+=AttackStarted;Controller.Battle.DodgeResolved+=DodgeResolved;Controller.Notice+=Notify;
                previousLevel=Controller.Data.Character.Level;
                if(!Controller.Data.Settings.OnboardingSeen)Interface.ShowWelcome();
                else if(Controller.Data.PendingOfflineGold>0)Interface.ShowOffline();
            }
            if(UnityEngine.Object.FindAnyObjectByType<AudioListener>()==null){var camera=Camera.main;if(camera!=null)camera.gameObject.AddComponent<AudioListener>();}
            sound=GetComponent<AudioSource>();if(sound==null)sound=gameObject.AddComponent<AudioSource>();sound.volume=.12f;sound.spatialBlend=0;
            attackSound=Tone(170,.07f);rewardSound=Tone(680,.2f);
        }
        private void OnDisable()
        {
            if(Controller!=null){if(Controller.Battle!=null){Controller.Battle.PlayerDefeated-=PlayerDefeated;Controller.Battle.Hit-=ShowHit;Controller.Battle.Defeated-=Defeated;Controller.Battle.AttackStarted-=AttackStarted;Controller.Battle.DodgeResolved-=DodgeResolved;}Controller.Notice-=Notify;}
            if(attackSound!=null)Destroy(attackSound);if(rewardSound!=null)Destroy(rewardSound);
            for(int i=particles.Count-1;i>=0;i--)if(particles[i].Rect!=null)Destroy(particles[i].Rect.gameObject);particles.Clear();
        }
        private static AudioClip Tone(float frequency,float duration)
        {
            const int rate=22050;var values=new float[(int)(rate*duration)];
            for(int i=0;i<values.Length;i++){float t=(float)i/rate;values[i]=Mathf.Sin(2*Mathf.PI*frequency*t)*Mathf.Exp(-t*24)*.3f;}
            var clip=AudioClip.Create("Generated tone",values.Length,1,rate,false);clip.SetData(values,0);return clip;
        }
        private void Play(AudioClip clip){if(Controller.Data.Settings.SoundEnabled&&sound!=null)sound.PlayOneShot(clip);}
        private void ShowHit(bool player,int damage,bool critical)
        {
            if(Interface.CurrentPage!="Battle"||DamageText==null)return;
            if(damage<=0)return;
            DamageText.text=(critical?LocalizationService.Text("critical")+" ":"")+"−"+damage;
            DamageText.color=player?new Color(1,.91f,.61f):new Color(1,.58f,.52f);
            var target=player?Enemy:Hero;
            if(player)enemyHitClock=.38f;else hitClock=.38f;
            if(target!=null)SpawnImpact(target,critical,player);
            shakeClock=critical ? .24f : .16f;shakeStrength=critical?18:10;
            flashClock=critical ? .12f : .08f;flashColor=player?new Color(1,.82f,.4f,.24f):new Color(1,.25f,.22f,.27f);
            PlaceDamageText(target);Play(attackSound);
        }
        private void AttackStarted(bool player,int unused,bool heavy)
        {
            if(player)heroAttackClock=heavy ? .38f : .3f;else{enemyAttackClock=heavy ? .62f : .44f;enemyHeavyAttack=heavy;}
        }
        private void DodgeResolved(bool success)
        {
            if(!success)return;
            dodgeClock=.72f;
            if(DamageText!=null){DamageText.text=LocalizationService.Text("dodge_success");DamageText.color=new Color(.72f,1f,.72f);}
            flashClock=.14f;flashColor=new Color(.64f,1f,.66f,.25f);shakeClock=.09f;shakeStrength=5;
            Play(rewardSound);
        }
        public void Dodge()
        {
            if(!Controller.Battle.TryDodge())
            {
                if(DamageText!=null&&Controller.Battle.DodgeCooldownRemaining>0){DamageText.text=LocalizationService.Text("dodge_cooldown",Mathf.CeilToInt(Controller.Battle.DodgeCooldownRemaining));DamageText.color=new Color(.92f,.95f,.8f);}
                return;
            }
            dodgeClock=.72f;
            if(DamageText!=null){DamageText.text=LocalizationService.Text("dodge_ready");DamageText.color=new Color(.88f,1f,.75f);}
        }
        public void ResetBattlePose(){animatedEnemy=null;defeatClock=.5f;ChooseEnemyLane(true);}
        private void PlayerDefeated(){Notify(LocalizationService.Text("defeat_tip"));}
        private void Defeated(){defeatClock=.5f;shakeClock=.22f;shakeStrength=12;flashClock=.12f;flashColor=new Color(1,.88f,.55f,.2f);ChooseEnemyLane(false);if(Controller.Data.Kills==0){Notify(LocalizationService.Text("stage_clear",Controller.Data.Stage-1));Play(rewardSound);}}
        private void ChooseEnemyLane(bool immediate)
        {
            enemyTarget=new Vector2(Random.Range(.42f,.88f),Random.Range(.34f,.68f));
            enemyRetargetClock=Random.Range(2.2f,4.2f);
            if(immediate)enemyPosition=enemyTarget;
        }
        public void MoveHeroToScreen(Vector2 screenPosition)
        {
            if(Combatants==null||!RectTransformUtility.ScreenPointToLocalPointInRectangle(Combatants,screenPosition,null,out var local))return;
            var rect=Combatants.rect;
            if(rect.width<=0||rect.height<=0)return;
            heroTarget=ClampArenaPosition(new Vector2(local.x/rect.width+.5f,local.y/rect.height+.5f));
        }
        public void DashHero(Vector2 screenDirection)
        {
            if(Combatants==null||!Controller.Battle.TryDodge())return;
            Vector2 direction=new Vector2(screenDirection.x*Combatants.rect.height/Mathf.Max(1,Combatants.rect.width),screenDirection.y).normalized;
            heroTarget=ClampArenaPosition(heroPosition+direction*.24f);
            dashDirection=direction;dashClock=.2f;
        }
        private static Vector2 ClampArenaPosition(Vector2 point)=>new Vector2(Mathf.Clamp(point.x,.1f,.9f),Mathf.Clamp(point.y,.29f,.71f));
        public void Notify(string message)=>Interface?.Notify(message);
        public void Select(string page)=>Interface.Select(page);
        public void RefreshLanguage(){Interface?.RefreshLanguage();if(settingsPanel!=null)settingsPanel.Refresh();}
        public void Settings()
        {
            if(settingsPanel==null)settingsPanel=LanguageSettingsPanel.Create(transform,Controller);
            settingsPanel.gameObject.SetActive(true);settingsPanel.Refresh();
        }
        private void Update()
        {
            if(Interface==null||!Controller.Ready)return;Interface.Tick();
            if(previousLevel!=Controller.Data.Character.Level){previousLevel=Controller.Data.Character.Level;Notify(LocalizationService.Text("level_up",previousLevel));Play(rewardSound);}
            if(Interface.CurrentPage!="Battle"||Hero==null||Enemy==null)return;
            hitClock=Mathf.Max(0,hitClock-Time.deltaTime);enemyHitClock=Mathf.Max(0,enemyHitClock-Time.deltaTime);
            heroAttackClock=Mathf.Max(0,heroAttackClock-Time.deltaTime);enemyAttackClock=Mathf.Max(0,enemyAttackClock-Time.deltaTime);dodgeClock=Mathf.Max(0,dodgeClock-Time.deltaTime);
            shakeClock=Mathf.Max(0,shakeClock-Time.deltaTime);flashClock=Mathf.Max(0,flashClock-Time.deltaTime);defeatClock=Mathf.Max(0,defeatClock-Time.deltaTime);
            if(animatedHero!=Hero){animatedHero=Hero;heroHome=Vector2.zero;heroScale=Hero.localScale;SetPointAnchor(Hero,heroPosition);}
            if(animatedEnemy!=Enemy){animatedEnemy=Enemy;enemyHome=Vector2.zero;enemyScale=Enemy.localScale;SetPointAnchor(Enemy,enemyPosition);}
            float width=Hero.parent is RectTransform parent?parent.rect.width:540f;
            float height=Hero.parent is RectTransform area?area.rect.height:1000f;
            heroPosition=Vector2.MoveTowards(heroPosition,heroTarget,Time.deltaTime*1.15f);
            enemyRetargetClock-=Time.deltaTime;
            if(enemyRetargetClock<=0)ChooseEnemyLane(false);
            enemyPosition=Vector2.MoveTowards(enemyPosition,enemyTarget,Time.deltaTime*.095f);
            SetPointAnchor(Hero,heroPosition);SetPointAnchor(Enemy,enemyPosition);
            float separation=Vector2.Distance(new Vector2((heroPosition.x-enemyPosition.x)*width/height,heroPosition.y-enemyPosition.y),Vector2.zero);
            Controller.Battle.SetPlayerInRange(separation<=.2f);
            if(WorldBackground!=null)WorldBackground.anchoredPosition=new Vector2((.5f-heroPosition.x)*width*.075f,(.5f-heroPosition.y)*height*.07f);
            if(dashClock>0){heroPosition=ClampArenaPosition(heroPosition+dashDirection*Time.deltaTime*1.65f);heroTarget=heroPosition;SetPointAnchor(Hero,heroPosition);dashClock=Mathf.Max(0,dashClock-Time.deltaTime);}
            float walk=Mathf.Sin(Time.time*12f);
            float attackProgress=Controller.Battle.PlayerAttackProgress;
            float windup=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,.96f,attackProgress));
            float heroStrike=heroAttackClock>0?Mathf.Sin((1-heroAttackClock/.38f)*Mathf.PI):0;
            float enemyDuration=enemyHeavyAttack ? .62f : .44f;
            float enemyStrike=enemyAttackClock>0?Mathf.Sin((1-enemyAttackClock/enemyDuration)*Mathf.PI):0;
            float evade=dodgeClock>0?Mathf.Sin((1-dodgeClock/.72f)*Mathf.PI):0;
            float heroRecoil=hitClock>0?Mathf.Sin(hitClock/.38f*Mathf.PI):0;
            float enemyRecoil=enemyHitClock>0?Mathf.Sin(enemyHitClock/.38f*Mathf.PI):0;
            Hero.anchoredPosition=heroHome+new Vector2(walk*width*.009f+windup*width*.018f+heroStrike*width*.07f-heroRecoil*width*.035f+evade*width*.045f,Mathf.Abs(walk)*8+heroStrike*22+evade*35);
            Enemy.anchoredPosition=enemyHome+new Vector2(-Mathf.Sin(Time.time*6f)*width*.008f-enemyStrike*width*(enemyHeavyAttack ? .08f : .055f)+enemyRecoil*width*.028f,Mathf.Abs(Mathf.Sin(Time.time*6f))*8+enemyStrike*(enemyHeavyAttack?35:20));
            Hero.localEulerAngles=new Vector3(0,0,-heroStrike*18+heroRecoil*22+Mathf.Sin(Time.time*8f)*3);
            Hero.localScale=Vector3.Scale(heroScale,new Vector3(1+heroStrike*.16f-evade*.18f,1-heroStrike*.13f+evade*.18f,1));
            Enemy.localEulerAngles=new Vector3(0,0,enemyStrike*12+enemyRecoil*Mathf.Sin(Time.time*75f)*13);
            float appear=defeatClock>0?Mathf.Abs(1-defeatClock/.25f):1;
            Enemy.localScale=Vector3.Scale(enemyScale,new Vector3((1+enemyStrike*.18f+enemyRecoil*.15f)*appear,(1-enemyStrike*.13f+enemyRecoil*.14f)*appear,1));
            Enemy.GetComponent<Image>().color=new Color(1,1,1,appear);
            if(Combatants!=null)Combatants.anchoredPosition=shakeClock>0?Random.insideUnitCircle*shakeStrength*(shakeClock/.24f):Vector2.zero;
            if(ImpactFlash!=null){var color=flashColor;color.a=flashClock>0?flashColor.a*(flashClock/.14f):0;ImpactFlash.color=color;}
            UpdateParticles();
            if(DamageText!=null){if(DamageText.text.Length>0){DamageText.rectTransform.anchoredPosition+=new Vector2(0,Time.deltaTime*70);if(hitClock==0&&enemyHitClock==0&&dodgeClock==0)DamageText.text="";}}
        }
        private static void SetPointAnchor(RectTransform rect,Vector2 point)
        {
            if(rect==null)return;
            rect.anchorMin=rect.anchorMax=point;
        }
        private void PlaceDamageText(RectTransform target)
        {
            if(target==null||DamageText==null)return;
            DamageText.rectTransform.anchoredPosition=target.anchoredPosition+new Vector2(0,target.rect.height*.34f);
        }
        private void SpawnImpact(RectTransform target,bool critical,bool enemyHit)
        {
            if(Combatants==null)return;
            int count=critical?13:8;Color tint=enemyHit?new Color(1,.83f,.35f):new Color(.64f,.9f,1f);
            for(int i=0;i<count;i++)
            {
                float angle=(Mathf.PI*2*i/count)+Random.Range(-.2f,.2f);
                var go=new GameObject("ImpactSpark",typeof(RectTransform),typeof(Image));var rect=go.GetComponent<RectTransform>();rect.SetParent(Combatants,false);
                rect.localPosition=target.localPosition+new Vector3(Random.Range(-18f,18f),Random.Range(-15f,15f),0);rect.sizeDelta=new Vector2(Random.Range(5f,10f),Random.Range(13f,24f));rect.localEulerAngles=new Vector3(0,0,angle*Mathf.Rad2Deg+90);
                var image=go.GetComponent<Image>();image.sprite=AdventureUI.LoadSprite("UiWhite");image.color=critical?Color.white:tint;image.raycastTarget=false;
                particles.Add(new ImpactParticle{Rect=rect,Image=image,Direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),Duration=Random.Range(.22f,.38f),Speed=Random.Range(150f,290f)});
            }
        }
        private void UpdateParticles()
        {
            for(int i=particles.Count-1;i>=0;i--)
            {
                var particle=particles[i];particle.Age+=Time.deltaTime;
                if(particle.Rect==null||particle.Age>=particle.Duration){if(particle.Rect!=null)Destroy(particle.Rect.gameObject);particles.RemoveAt(i);continue;}
                float life=particle.Age/particle.Duration;particle.Rect.localPosition+=new Vector3(particle.Direction.x,particle.Direction.y,0)*particle.Speed*Time.deltaTime;
                particle.Rect.localScale=Vector3.one*Mathf.Lerp(1,.15f,life);var color=particle.Image.color;color.a=1-life;particle.Image.color=color;
            }
        }
    }
}
