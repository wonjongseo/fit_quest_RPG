using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FitQuest
{
    /// <summary>모바일 세로 화면 구성. 보상 계산과 저장은 GameController에 위임한다.</summary>
    public sealed class AdventureUI
    {
        public static readonly Color Ink=C("203C35"), Muted=C("768079"), Paper=C("F3F0E6"), Surface=C("FFFEF8"), Green=C("23664E"), Gold=C("DCAA4D"), Line=C("DFE4D8");
        private readonly GameView view;private readonly GameController game;
        private RectTransform root,pageRoot,arena,hero,enemy;private Text goldText,levelText,subtitle,stageText,stepsText,healthLabel,monsterLabel,activityXp,toast;
        private Image xpBar,stepBar,enemyImage,journeyBar;private GameObject battlePage,otherPage,modal;
        private readonly List<Action> bindings=new List<Action>();private readonly List<(string,Image,Text)> nav=new List<(string,Image,Text)>();
        private Text saveWarning;private float nextRefresh;private int inventoryCount=-1;
        private Sprite slime,boss;private bool lastBoss;private string page="Battle",language;private float toastUntil;
        public string CurrentPage=>page;
        private static Sprite rounded,white;
        private static string T(string key,params object[] args)=>LocalizationService.Text(key,args);
        public AdventureUI(GameView view)
        {
            this.view=view;game=view.Controller;
            foreach(Transform child in view.transform.Cast<Transform>().ToArray()){child.gameObject.SetActive(false);Remove(child.gameObject);}
            var canvas=view.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=view.GetComponent<CanvasScaler>();scaler.referenceResolution=new Vector2(540,1000);scaler.matchWidthOrHeight=.5f;
            if(EventSystem.current!=null)EventSystem.current.pixelDragThreshold=8;
            Box("Backdrop",view.transform,Vector2.zero,Vector2.one,Paper,false);
            root=Rect("SafeArea",view.transform,Vector2.zero,Vector2.one);root.gameObject.AddComponent<SafeArea>();
            BuildHeader();BuildNavigation();
            pageRoot=Rect("Pages",root,new Vector2(.025f,.115f),new Vector2(.975f,.875f));
            toast=Label(root,new Vector2(.07f,.865f),new Vector2(.93f,.9f),15,Green,TextAnchor.MiddleCenter);toast.gameObject.SetActive(false);
            saveWarning=Label(root,new Vector2(.05f,.107f),new Vector2(.95f,.126f),11,C("A04430"),TextAnchor.MiddleCenter);
            saveWarning.gameObject.SetActive(false);
            Select("Battle");language=LocalizationService.Language;
        }
        public void Select(string value){if(!game.Ready&&Application.isPlaying)return;page=value;BuildPage();}
        public void RefreshLanguage(){BuildHeaderText();BuildPage();language=LocalizationService.Language;}
        private void BuildHeader()
        {
            var avatar=Box("Avatar",root,new Vector2(.045f,.9f),new Vector2(.17f,.977f),C("E1E8D8"));
            var art=Picture(avatar.transform,Vector2.zero,Vector2.one,"Hero");art.preserveAspect=true;
            levelText=Label(root,new Vector2(.2f,.925f),new Vector2(.64f,.978f),25,Ink);view.Header=levelText;
            subtitle=Label(root,new Vector2(.2f,.9f),new Vector2(.64f,.932f),13,Muted);
            goldText=Label(root,new Vector2(.65f,.936f),new Vector2(.84f,.977f),20,Ink,TextAnchor.MiddleRight);
            Icon(root,new Vector2(.62f,.945f),new Vector2(.66f,.967f),"coin",Gold);
            Button(root,new Vector2(.86f,.93f),new Vector2(.96f,.975f),"SET",()=>view.Settings(),C("E4E9DF"),Ink,13);
            xpBar=Bar(root,new Vector2(.2f,.889f),new Vector2(.95f,.895f),Green);view.ExperienceBar=xpBar;
            BuildHeaderText();
        }
        private void BuildHeaderText()
        {
            subtitle.text=T(SimulationMode.Enabled?"simulation_label":"journey_subtitle");subtitle.font=LocalizationService.Font;
            var settings=root.Find("Button_SET");if(settings!=null){var label=settings.GetComponentInChildren<Text>();label.text=T("SET");label.font=LocalizationService.Font;}
        }
        private void BuildNavigation()
        {
            var tray=Box("Navigation",root,new Vector2(.025f,.012f),new Vector2(.975f,.095f),Surface);
            string[] keys={"Battle","Character","Activity","Quest","Shop"};string[] icons={"sword","hero","steps","quest","bag"};
            for(int i=0;i<keys.Length;i++)
            {
                string key=keys[i];float left=i*.2f;
                var bg=Box(key,tray.transform,new Vector2(left+.012f,.08f),new Vector2(left+.188f,.92f),Surface);
                var button=bg.gameObject.AddComponent<Button>();button.targetGraphic=bg;button.onClick.AddListener(()=>view.Select(key));
                Icon(bg.transform,new Vector2(.31f,.48f),new Vector2(.69f,.91f),icons[i],Green);
                var label=Label(bg.transform,new Vector2(.01f,.02f),new Vector2(.99f,.45f),13,Muted,TextAnchor.MiddleCenter);
                nav.Add((key,bg,label));
            }
        }
        private void BuildPage()
        {
            nextRefresh=0;inventoryCount=game.Data?.Inventory.Count??0;
            pageRoot.anchorMin=page=="Battle"?Vector2.zero:new Vector2(.025f,.115f);
            pageRoot.anchorMax=page=="Battle"?Vector2.one:new Vector2(.975f,.875f);
            pageRoot.SetAsFirstSibling();
            bindings.Clear();foreach(Transform child in pageRoot.Cast<Transform>().ToArray()){child.gameObject.SetActive(false);Remove(child.gameObject);}
            battlePage=null;otherPage=null;
            foreach(var entry in nav){entry.Item2.color=entry.Item1==page?C("E2EBDD"):Surface;entry.Item3.text=T(entry.Item1=="Shop"?"equipment":entry.Item1);entry.Item3.font=LocalizationService.Font;entry.Item3.color=entry.Item1==page?Green:Muted;}
            if(page=="Battle"){BuildBattle();return;}
            var title=Label(pageRoot,new Vector2(.01f,.91f),new Vector2(.99f,1),30,Ink);title.text=T(page=="Shop"?"equipment":page);view.Details=title;
            var scrollObj=new GameObject("Scroll",typeof(RectTransform),typeof(ScrollRect));var sr=scrollObj.GetComponent<RectTransform>();sr.SetParent(pageRoot,false);sr.anchorMin=Vector2.zero;sr.anchorMax=new Vector2(1,.9f);sr.offsetMin=sr.offsetMax=Vector2.zero;
            var viewport=Rect("Viewport",sr,Vector2.zero,Vector2.one);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect("Content",viewport,Vector2.zero,Vector2.one);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=14;layout.padding=new RectOffset(0,0,0,20);layout.childControlHeight=true;layout.childForceExpandHeight=false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=scrollObj.GetComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            otherPage=scrollObj;
            if(page=="Character")BuildCharacter(content);
            else if(page=="Activity")BuildActivity(content);
            else if(page=="Quest")BuildQuests(content);
            else BuildEquipment(content);
        }
        private void BuildBattle()
        {
            var section=Rect("Battle",pageRoot,Vector2.zero,Vector2.one);battlePage=section.gameObject;
            var scene=Rect("FullScreenBattle",section,new Vector2(0,0),new Vector2(1,1));scene.gameObject.AddComponent<RectMask2D>();
            var background=Picture(scene,Vector2.zero,Vector2.one,"Forest");background.preserveAspect=false;view.WorldBackground=background.rectTransform;
            bindings.Add(()=>background.sprite=LoadSprite(RegionArt(game.Battle.Region.Id)));
            var atmosphere=Box("Atmosphere",scene,Vector2.zero,Vector2.one,new Color(.035f,.07f,.09f,.12f),false);atmosphere.raycastTarget=false;
            var skyline=Box("SceneShade",scene,new Vector2(0,.37f),new Vector2(1,.63f),new Color(.08f,.12f,.11f,.3f),false);skyline.raycastTarget=false;
            var swipeRect=Rect("BattleSwipeArea",scene,Vector2.zero,Vector2.one);var swipeGraphic=swipeRect.gameObject.AddComponent<Image>();swipeGraphic.color=Color.clear;swipeGraphic.raycastTarget=true;
            var swipeInput=swipeRect.gameObject.AddComponent<BattleSwipeInput>();swipeInput.View=view;
            var top=Box("EncounterPanel",scene,new Vector2(.035f,.775f),new Vector2(.965f,.89f),new Color(.045f,.08f,.075f,.88f));
            var eyebrow=Label(top.transform,new Vector2(.04f,.62f),new Vector2(.96f,.96f),12,new Color(.77f,.86f,.7f));
            bindings.Add(()=>{int remaining=Math.Max(0,5-game.Data.Kills);eyebrow.text=(game.Battle.Monster.IsBoss?T("boss"):T("encounter",game.Data.Kills+1,game.Balance.MonstersPerStage,T(game.Battle.Monster.Name)))+"     "+(game.Data.Stage%5==0?T("chapter_ready"):T("chapter_next",remaining));});
            stageText=Label(top.transform,new Vector2(.04f,.08f),new Vector2(.72f,.68f),22,Color.white);view.Details=stageText;
            var auto=Box("Auto",top.transform,new Vector2(.76f,.14f),new Vector2(.96f,.67f),new Color(.46f,.71f,.41f,.9f));Label(auto.transform,Vector2.zero,Vector2.one,11,Color.white,TextAnchor.MiddleCenter).text=T("auto_label");
            var regionBadge=Label(scene,new Vector2(.05f,.735f),new Vector2(.95f,.775f),13,Color.white,TextAnchor.MiddleCenter);
            bindings.Add(()=>regionBadge.text=T("region_"+game.Battle.Region.Id)+"  ·  "+T("region_stage",T("region_"+game.Battle.Region.Id),game.Data.Stage));
            var platform=Box("BattlePlatform",scene,new Vector2(.04f,.18f),new Vector2(.96f,.27f),new Color(.09f,.16f,.13f,.8f));platform.raycastTarget=false;
            var combatants=Rect("Combatants",scene,Vector2.zero,Vector2.one);view.Combatants=combatants;
            hero=Picture(combatants,new Vector2(.34f,.46f),new Vector2(.34f,.46f),"Hero").rectTransform;hero.sizeDelta=new Vector2(220,330);hero.pivot=new Vector2(.5f,.42f);view.Hero=hero;
            enemyImage=Picture(combatants,new Vector2(.58f,.47f),new Vector2(.58f,.47f),"Slime");enemy=enemyImage.rectTransform;enemy.sizeDelta=new Vector2(190,250);enemy.pivot=new Vector2(.5f,.42f);view.Enemy=enemy;
            bindings.Add(()=>{string region=game.Battle.Region.Id;enemyImage.color=region=="frost"?new Color(.7f,.86f,1):region=="volcano"?new Color(1,.68f,.52f):region=="ruins"?new Color(1,.82f,.58f):Color.white;});
            slime=LoadSprite("Slime");boss=LoadSprite("Guardian");lastBoss=false;
            var aura=Picture(combatants,new Vector2(.34f,.46f),new Vector2(.34f,.46f),"Icon-hero");aura.name="WalkAura";aura.rectTransform.sizeDelta=new Vector2(230,230);aura.transform.SetAsFirstSibling();aura.color=Color.clear;
            bindings.Add(()=>{string value=game.Data.WalkAura;aura.color=value=="dawn"?new Color(1,.76f,.3f,.85f):value=="lantern"?new Color(.66f,1,.48f,.8f):Color.clear;});
            var heroName=Label(scene,new Vector2(.055f,.69f),new Vector2(.48f,.73f),14,Color.white);bindings.Add(()=>heroName.text=T("job_"+game.Data.JobId)+"  Lv."+game.Data.Character.Level);
            healthLabel=Label(scene,new Vector2(.055f,.235f),new Vector2(.39f,.265f),12,Color.white);
            monsterLabel=Label(scene,new Vector2(.61f,.65f),new Vector2(.96f,.69f),15,Color.white,TextAnchor.MiddleRight);
            var playerPlate=Box("PlayerVitals",scene,new Vector2(.055f,.215f),new Vector2(.46f,.235f),new Color(.035f,.08f,.07f,.8f));
            view.PlayerHealthBar=Bar(playerPlate.transform,new Vector2(0,0),new Vector2(1,1),C("9BC77A"));
            var enemyPlate=Box("EnemyVitals",scene,new Vector2(.54f,.625f),new Vector2(.955f,.645f),new Color(.035f,.08f,.07f,.8f));
            view.MonsterHealthBar=Bar(enemyPlate.transform,new Vector2(0,0),new Vector2(1,1),C("E2A76C"));
            var warning=Label(scene,new Vector2(.25f,.45f),new Vector2(.75f,.57f),18,new Color(1,.89f,.55f),TextAnchor.MiddleCenter);warning.name="Telegraph";
            bindings.Add(()=>warning.text=game.Battle.RecoveryRemaining>0?T("recovering",Mathf.CeilToInt(game.Battle.RecoveryRemaining)):game.Battle.HeavyAttackPending&&game.Battle.MonsterAttackProgress>.55f?T("boss_warning"):game.Battle.MonsterAttackProgress>.78f?T("attack_warning"):T("region_"+game.Battle.Region.Id));
            view.DamageText=Label(scene,new Vector2(.25f,.4f),new Vector2(.75f,.52f),28,Color.white,TextAnchor.MiddleCenter);view.DamageText.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
            var dodge=Button(scene,new Vector2(.69f,.29f),new Vector2(.96f,.38f),"dodge",view.Dodge,C("D9E8D1"),Green,16);dodge.name="Button_dodge";
            bindings.Add(()=>{dodge.interactable=game.Battle.DodgeCooldownRemaining<=0&&game.Battle.RecoveryRemaining<=0;dodge.GetComponentInChildren<Text>().text=dodge.interactable?T("dodge"):T("dodge_cooldown",game.Battle.DodgeCooldownRemaining);});
            var swipeHint=Label(scene,new Vector2(.12f,.275f),new Vector2(.88f,.31f),12,new Color(.96f,.96f,.87f),TextAnchor.MiddleCenter);bindings.Add(()=>swipeHint.text=T(game.Battle.PlayerInRange?"move_hint":"chase_hint"));
            var hud=Box("WalkHUD",scene,new Vector2(.05f,.105f),new Vector2(.95f,.2f),new Color(.96f,.96f,.91f,.95f));
            Label(hud.transform,new Vector2(.035f,.54f),new Vector2(.39f,.93f),12,Muted).text=T("today_steps");
            stepsText=Label(hud.transform,new Vector2(.035f,.08f),new Vector2(.43f,.62f),22,Ink);view.Summary=stepsText;
            activityXp=Label(hud.transform,new Vector2(.46f,.55f),new Vector2(.97f,.91f),12,Green,TextAnchor.MiddleRight);
            stepBar=Bar(hud.transform,new Vector2(.46f,.22f),new Vector2(.97f,.39f),Green);
            Button(scene,new Vector2(.035f,.205f),new Vector2(.25f,.255f),"grow_now",()=>view.Select("Character"),Green,Color.white,12);
            Button(scene,new Vector2(.75f,.205f),new Vector2(.965f,.255f),"activity_view",()=>view.Select("Activity"),C("E4E9DF"),Green,12);
            var impactFlash=Box("ImpactFlash",scene,Vector2.zero,Vector2.one,Color.clear,false);impactFlash.raycastTarget=false;view.ImpactFlash=impactFlash;
        }
        private RectTransform Card(Transform parent,float height)
        {
            var card=Box("Card",parent,Vector2.zero,Vector2.one,Surface);var layout=card.gameObject.AddComponent<LayoutElement>();layout.preferredHeight=height;return card.rectTransform;
        }
        private Text Bound(Transform parent,Vector2 min,Vector2 max,int size,Color color,Func<string> getter)
        {
            var label=Label(parent,min,max,size,color);bindings.Add(()=>{if(label!=null)label.text=getter();});label.text=getter();return label;
        }
        private void BuildCharacter(Transform content)
        {
            var stats=Card(content,180);Picture(stats,new Vector2(.02f,.04f),new Vector2(.34f,.96f),"Hero");
            Bound(stats,new Vector2(.36f,.67f),new Vector2(.95f,.94f),24,Ink,()=>T("traveler_level",game.Data.Character.Level));
            Bound(stats,new Vector2(.36f,.13f),new Vector2(.95f,.67f),16,Muted,()=>T("stat_summary",ProgressionService.Attack(game.Data,game.Balance),ProgressionService.MaxHealth(game.Data,game.Balance),AdventureProgression.Defense(game.Data,game.Balance)));
            var jobs=Card(content,260);
            Bound(jobs,new Vector2(.06f,.76f),new Vector2(.94f,.97f),18,Ink,()=>T("job_status",T("job_"+game.Data.JobId),game.Balance.JobUnlockLevel));
            int jobIndex=0;
            foreach(var definition in game.Balance.Jobs)
            {
                string id=definition.Id;float y=.51f-jobIndex++*.23f;
                Bound(jobs,new Vector2(.06f,y),new Vector2(.65f,y+.21f),13,Muted,()=>T("job_"+id)+" · "+T("job_desc_"+id));
                var choose=Button(jobs,new Vector2(.68f,y+.02f),new Vector2(.94f,y+.19f),"job_select",()=>game.SelectJob(id),Green,Color.white,13);
                bindings.Add(()=>{choose.interactable=game.Data.Character.Level>=game.Balance.JobUnlockLevel&&game.Data.JobId!=id;choose.GetComponentInChildren<Text>().text=T(game.Data.JobId==id?"equipped":"job_select");});
            }
            var skills=Card(content,210);
            Bound(skills,new Vector2(.06f,.68f),new Vector2(.94f,.96f),18,Ink,()=>T("skill_status",T("skill_"+game.Data.JobId),game.Data.SkillLevel));
            Bound(skills,new Vector2(.06f,.39f),new Vector2(.94f,.69f),14,Muted,()=>T("skill_cooldown",game.Data.SkillCooldownRemaining));
            var automatic=Button(skills,new Vector2(.06f,.08f),new Vector2(.48f,.34f),"",game.ToggleAutoSkill,C("E6EADF"),Green,13);
            var improve=Button(skills,new Vector2(.52f,.08f),new Vector2(.94f,.34f),"",game.UpgradeSkill,Green,Color.white,13);
            bindings.Add(()=>{automatic.GetComponentInChildren<Text>().text=T(game.Data.AutoSkill?"skill_auto_on":"skill_auto_off");improve.GetComponentInChildren<Text>().text=T("skill_upgrade",AdventureProgression.SkillUpgradeCost(game.Data));improve.interactable=AdventureProgression.Job(game.Data,game.Balance)!=null&&game.Data.SkillLevel<game.Balance.MaxSkillLevel&&game.Data.Character.GrowthPoints>=AdventureProgression.SkillUpgradeCost(game.Data);});
            var regions=Card(content,170);
            Bound(regions,new Vector2(.06f,.08f),new Vector2(.94f,.92f),16,Ink,()=>string.Join("\n",game.Balance.Regions.Select(x=>T("region_progress",T("region_"+x.Id),x.FirstStage,T(game.Data.Stage>=x.FirstStage?"region_open":"region_locked")))));
            foreach(bool growth in new[]{false,true})
            {
                var card=Card(content,188);
                Bound(card,new Vector2(.06f,.73f),new Vector2(.94f,.96f),19,Ink,()=>T(growth?"growth_title":"forge_title"));
                Bound(card,new Vector2(.06f,.52f),new Vector2(.94f,.74f),13,Muted,()=>growth?T("growth_available",game.Data.Character.GrowthPoints):T("gold_available",game.Data.Character.Gold));
                foreach(bool attack in new[]{true,false})
                {
                    bool a=attack,g=growth;float x=attack?.05f:.52f;
                    var button=Button(card,new Vector2(x,.1f),new Vector2(x+.43f,.45f),"",()=>{game.Upgrade(a,g);},g?Green:C("E6EADF"),g?Color.white:Ink,14);
                    var text=button.GetComponentInChildren<Text>();
                    bindings.Add(()=>{long cost=g?1:ProgressionService.UpgradeCost(game.Data,game.Balance,a);text.text=T(a?"attack_upgrade":"health_upgrade",cost);button.interactable=(g?game.Data.Character.GrowthPoints:game.Data.Character.Gold)>=cost;});
                }
            }
            var tip=Card(content,86);Label(tip,new Vector2(.06f,.12f),new Vector2(.94f,.88f),14,Muted).text=T("growth_tip");
        }
        private void BuildActivity(Transform content)
        {
            var steps=Card(content,160);
            Bound(steps,new Vector2(.06f,.67f),new Vector2(.94f,.95f),17,Muted,()=>T("today_steps"));
            Bound(steps,new Vector2(.06f,.28f),new Vector2(.94f,.7f),34,Ink,()=>T("steps_value",ProgressionService.Steps(game.Data,game.Day)));
            Bound(steps,new Vector2(.06f,.04f),new Vector2(.94f,.29f),12,Muted,()=>T(SimulationMode.Enabled?"mock":"health_"+game.HealthState));
            var metrics=Card(content,180);
            Bound(metrics,new Vector2(.06f,.08f),new Vector2(.94f,.92f),16,Ink,()=>{
                var value=game.Today;
                bool current=value!=null&&value.Day==game.Day;
                return string.Join("\n",new[]{
                    current&&value.HasDistance?T("distance_value",value.DistanceMeters/1000):T("distance_missing"),
                    current&&value.HasExercise?T("exercise_value",value.ExerciseMinutes):T("exercise_missing"),
                    current&&value.HasCalories?T("calories_value",value.ActiveCalories):T("calories_missing"),
                    current&&value.HasSleep?T("sleep_value",value.SleepMinutes/60):T("sleep_missing")});
            });
            var connect=Card(content,165);
            Bound(connect,new Vector2(.06f,.61f),new Vector2(.94f,.93f),14,Muted,()=>game.Syncing?T("syncing"):game.Status);
            Button(connect,new Vector2(.05f,.12f),new Vector2(.58f,.48f),SimulationMode.Enabled?"MOCK +1,000 STEPS":"connect_health",()=>{if(SimulationMode.Enabled)game.AddMockSteps();else ShowHealthExplanation();},Green,Color.white,14);
            Button(connect,new Vector2(.62f,.12f),new Vector2(.95f,.48f),"SYNC",game.SyncHealth,C("E6EADF"),Ink,14);
            var history=Card(content,230);Label(history,new Vector2(.06f,.77f),new Vector2(.94f,.96f),17,Ink).text=T("recent_steps");
            Bound(history,new Vector2(.06f,.05f),new Vector2(.94f,.76f),14,Muted,()=>game.Data.HealthHistory.Count==0?T("no_history"):string.Join("\n",game.Data.HealthHistory.OrderByDescending(x=>x.Day).Take(7).Select(x=>x.Day+"     "+T("steps_value",x.RewardedSteps))));
            BuildWalkingJourney(content);
            var journal=Card(content,220);Label(journal,new Vector2(.06f,.8f),new Vector2(.94f,.97f),17,Ink).text=T("reward_history");
            Bound(journal,new Vector2(.06f,.05f),new Vector2(.94f,.79f),13,Muted,()=>game.Data.Journal.Count==0?T("no_history"):string.Join("\n\n",game.Data.Journal.Take(4).Select(x=>T("source_"+x.Source)+"  "+T("reward_line",x.Gold,x.Experience,x.Growth))));
            var privacy=Card(content,60);Button(privacy,new Vector2(.04f,.1f),new Vector2(.96f,.9f),"privacy",ShowPrivacy,C("E6EADF"),Ink,14);
        }
        private void BuildWalkingJourney(Transform content)
        {
            var card=Card(content,450);
            Bound(card,new Vector2(.06f,.83f),new Vector2(.94f,.97f),20,Ink,()=>game.Data.RecentWalkClaims.Length==0?T("walk_first_title"):T("walk_journey"));
            Bound(card,new Vector2(.06f,.68f),new Vector2(.94f,.84f),13,Muted,()=>game.Data.RecentWalkClaims.Length==0?T("walk_first_body")+"\n"+T("walk_no_streak"):T("walk_intro"));
            Bound(card,new Vector2(.06f,.56f),new Vector2(.94f,.69f),15,Green,()=>T("walk_today_progress",ProgressionService.Steps(game.Data,game.Day),WalkingJourney.Goal(game.Data)));
            journeyBar=Bar(card,new Vector2(.06f,.52f),new Vector2(.94f,.55f),Green);
            bindings.Add(()=>journeyBar.fillAmount=Mathf.Clamp01((float)ProgressionService.Steps(game.Data,game.Day)/WalkingJourney.Goal(game.Data)));
            Bound(card,new Vector2(.06f,.42f),new Vector2(.94f,.52f),12,Muted,()=>T("walk_goal_label"));
            float[] goals={500,1000,2000};
            for(int i=0;i<goals.Length;i++)
            {
                int target=(int)goals[i];float left=.06f+i*.3f;
                var button=Button(card,new Vector2(left,.34f),new Vector2(left+.27f,.42f),"walk_goal_"+target,()=>game.SetWalkGoal(target),C("E6EADF"),Green,11);
                bindings.Add(()=>button.interactable=game.Data.WalkGoal!=target);
            }
            var claim=Button(card,new Vector2(.06f,.22f),new Vector2(.94f,.32f),"walk_button",game.ClaimWalk,Green,Color.white,14);
            bindings.Add(()=>claim.interactable=WalkingJourney.CanClaim(game.Data,game.Day));
            Bound(card,new Vector2(.06f,.13f),new Vector2(.94f,.23f),13,Muted,()=>T("walk_count",game.Data.ClaimedWalkDays.Count)+"   "+string.Join(" · ",game.Data.RecentWalkClaims.Select(x=>DateTime.TryParse(x,out var date)?date.ToString("MM/dd"):"")));
            Bound(card,new Vector2(.06f,.02f),new Vector2(.94f,.13f),13,Muted,()=>T("walk_reward",game.Data.ClaimedWalkDays.Count+1,game.Data.ClaimedWalkDays.Count<game.Balance.WalkJourneyGold.Length?game.Balance.WalkJourneyGold[game.Data.ClaimedWalkDays.Count]:game.Balance.WalkDailyGold,game.Balance.WalkGrowthReward));
            var auraCard=Card(content,190);Bound(auraCard,new Vector2(.06f,.75f),new Vector2(.94f,.95f),18,Ink,()=>T("walk_aura_label"));
            string[] auras={"none","lantern","dawn"};for(int i=0;i<auras.Length;i++)
            {
                string id=auras[i];float y=.48f-i*.2f;
                var button=Button(auraCard,new Vector2(.06f,y),new Vector2(.94f,y+.17f),"aura_"+id,()=>game.SelectAura(id),id==game.Data.WalkAura?Green:C("E6EADF"),id==game.Data.WalkAura?Color.white:Green,13);
                bindings.Add(()=>{bool unlocked=id=="none"||id=="lantern"&&game.Data.ClaimedWalkDays.Count>=3||id=="dawn"&&game.Data.ClaimedWalkDays.Count>=7;button.interactable=unlocked&&game.Data.WalkAura!=id;button.GetComponentInChildren<Text>().text=unlocked?T("aura_"+id):T("aura_locked",id=="lantern"?3:7);});
            }
        }
        private void BuildQuests(Transform content)
        {
            var journeyTitle=Card(content,70);Label(journeyTitle,new Vector2(.06f,.1f),new Vector2(.94f,.9f),23,Ink).text=T("journey_title");
            int next=JourneyService.NextIndex(game.Data,game.Balance);
            var milestone=Card(content,155);
            Label(milestone,new Vector2(.06f,.74f),new Vector2(.94f,.96f),13,Muted).text=string.Join("  →  ",game.Balance.JourneyStages.Select(x=>x.ToString()));
            if(next<0)Label(milestone,new Vector2(.06f,.15f),new Vector2(.94f,.72f),18,Green).text=T("journey_complete");
            else
            {
                int stage=game.Balance.JourneyStages[next],gold=game.Balance.JourneyGold[next];
                Label(milestone,new Vector2(.06f,.45f),new Vector2(.94f,.75f),18,Ink).text=T("journey_stage",stage);
                var button=Button(milestone,new Vector2(.06f,.08f),new Vector2(.94f,.39f),"",()=>{game.ClaimJourney(stage);BuildPage();},Green,Color.white,14);
                bindings.Add(()=>{button.GetComponentInChildren<Text>().text=JourneyService.CanClaim(game.Data,stage)?T("claim_gold",gold):T("journey_locked",stage);button.interactable=JourneyService.CanClaim(game.Data,stage);});
            }
            var intro=Card(content,78);Label(intro,new Vector2(.06f,.1f),new Vector2(.94f,.9f),14,Muted).text=T("quest_intro");
            foreach(string quest in new[]{"walk","journey","hunt"})
            {
                string q=quest;var card=Card(content,160);
                Label(card,new Vector2(.06f,.67f),new Vector2(.94f,.95f),21,Ink).text=T("quest_"+q);
                Bound(card,new Vector2(.06f,.36f),new Vector2(.94f,.68f),15,Muted,()=>T("quest_progress",q=="hunt"?ProgressionService.Daily(game.Data,game.Day).Kills:ProgressionService.Steps(game.Data,game.Day),q=="hunt"?game.Balance.QuestKillTarget:q=="walk"?game.Balance.QuestStepTarget:game.Balance.DailyStepTarget));
                var button=Button(card,new Vector2(.06f,.07f),new Vector2(.94f,.33f),"",()=>game.ClaimQuest(q),Green,Color.white,14);
                bindings.Add(()=>{bool claimed=ProgressionService.Daily(game.Data,game.Day).Claimed.Contains(q);button.GetComponentInChildren<Text>().text=claimed?T("claimed"):T(q=="journey"?"claim_growth":"claim_gold",q=="walk"?150:200);button.interactable=!claimed&&(q=="hunt"?ProgressionService.Daily(game.Data,game.Day).Kills>=game.Balance.QuestKillTarget:ProgressionService.Steps(game.Data,game.Day)>=(q=="walk"?game.Balance.QuestStepTarget:game.Balance.DailyStepTarget));});
            }
            var offline=Card(content,160);Label(offline,new Vector2(.06f,.68f),new Vector2(.94f,.96f),21,Ink).text=T("offline_title");
            Bound(offline,new Vector2(.06f,.35f),new Vector2(.94f,.68f),14,Muted,()=>T("offline_detail",game.Data.PendingOfflineGold,game.Balance.MaxOfflineHours));
            var claim=Button(offline,new Vector2(.06f,.07f),new Vector2(.94f,.33f),"claim",game.ClaimOffline,Green,Color.white,14);bindings.Add(()=>claim.interactable=game.Data.PendingOfflineGold>0);
        }
        private void BuildEquipment(Transform content)
        {
            var intro=Card(content,100);Bound(intro,new Vector2(.06f,.08f),new Vector2(.94f,.92f),15,Muted,()=>T("inventory_count",game.Data.Inventory.Count)+"\n"+T("equipment_intro"));
            if(game.Data.Inventory.Count==0)
            {
                var empty=Card(content,220);Icon(empty,new Vector2(.39f,.48f),new Vector2(.61f,.89f),"bag",Gold);
                Label(empty,new Vector2(.08f,.05f),new Vector2(.92f,.45f),19,Ink,TextAnchor.MiddleCenter).text=T("empty_equipment");
            }
            foreach(var item in game.Data.Inventory.OrderByDescending(x=>x.Tier))
            {
                var card=Card(content,150);Icon(card,new Vector2(.055f,.22f),new Vector2(.2f,.8f),item.Kind=="weapon"?"sword":"shield",Green);
                Bound(card,new Vector2(.25f,.52f),new Vector2(.7f,.92f),17,Ink,()=>T(item.Kind)+" · "+T("tier",item.Tier)+" +"+item.Enhancement);
                Bound(card,new Vector2(.25f,.09f),new Vector2(.7f,.48f),14,Muted,()=>T(item.Kind=="weapon"?"equipment_attack":"equipment_health",item.Tier*(item.Kind=="weapon"?5:25)+item.Enhancement*(item.Kind=="weapon"?game.Balance.EnhanceAttack:game.Balance.EnhanceHealth)));
                string id=item.Id;var button=Button(card,new Vector2(.72f,.55f),new Vector2(.95f,.9f),"equip",()=>game.Equip(id),C("E6EADF"),Green,14);
                var enhance=Button(card,new Vector2(.72f,.08f),new Vector2(.95f,.46f),"",()=>game.Enhance(id),Green,Color.white,12);
                bindings.Add(()=>{enhance.GetComponentInChildren<Text>().text=item.Enhancement>=game.Balance.MaxEnhancement?T("enhance_max"):T("enhance_cost",AdventureProgression.EnhanceCost(item,game.Balance));enhance.interactable=item.Enhancement<game.Balance.MaxEnhancement&&game.Data.Character.Gold>=AdventureProgression.EnhanceCost(item,game.Balance);});
                bindings.Add(()=>{bool equipped=game.Data.Equipment.Any(x=>x.ItemId==id);button.GetComponentInChildren<Text>().text=T(equipped?"equipped":"equip");button.interactable=!equipped;});
            }
        }
        public void Tick()
        {
            if(!game.Ready)return;
            if(Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.1f;
            if(language!=LocalizationService.Language)RefreshLanguage();
            if(page=="Shop"&&inventoryCount!=game.Data.Inventory.Count)BuildPage();
            saveWarning.gameObject.SetActive(game.HasSaveError);saveWarning.text=T("save_warning");
            var d=game.Data;var c=d.Character;
            levelText.text=T("traveler_level",c.Level);levelText.font=LocalizationService.Font;
            goldText.text=c.Gold.ToString("N0");goldText.font=LocalizationService.Font;xpBar.fillAmount=(float)c.Experience/game.Balance.RequiredExperience(c.Level);
            foreach(var binding in bindings)binding();
            if(battlePage!=null)
            {
                stageText.text=T("region_stage",T("region_"+game.Battle.Region.Id),d.Stage);healthLabel.text=T("job_"+d.JobId)+" "+c.Health;monsterLabel.text=T(game.Battle.Monster.Name);
                view.PlayerHealthBar.fillAmount=(float)c.Health/ProgressionService.MaxHealth(d,game.Balance);
                view.MonsterHealthBar.fillAmount=(float)game.Battle.Monster.Health/game.Battle.Monster.MaxHealth;
                long steps=ProgressionService.Steps(d,game.Day);stepsText.text=T("steps_value",steps);
                activityXp.text=T("growth_small",c.GrowthPoints);stepBar.fillAmount=Mathf.Clamp01((float)steps/game.Balance.DailyStepTarget);
                if(lastBoss!=game.Battle.Monster.IsBoss){lastBoss=game.Battle.Monster.IsBoss;enemyImage.sprite=lastBoss?boss:slime;enemy.anchorMin=lastBoss?new Vector2(.48f,.25f):new Vector2(.58f,.29f);enemy.anchorMax=lastBoss?new Vector2(.99f,.69f):new Vector2(.94f,.64f);enemy.anchoredPosition=Vector2.zero;view.ResetBattlePose();}
            }
            if(toast.gameObject.activeSelf&&Time.unscaledTime>toastUntil)toast.gameObject.SetActive(false);
        }
        public void ShowActivityReceipt(ActivityReceipt receipt)
        {
            string progression=receipt.Levels>0?T("receipt_level",receipt.Levels):T("receipt_stats",receipt.Attack,receipt.MaxHealth);
            ShowModal("walk_journey","activity_receipt",new[]{("claim",(Action)CloseModal)});
            var body=modal.transform.Find("Panel/Text");if(body!=null)body.GetComponent<Text>().text=T("activity_receipt",receipt.Experience,receipt.Growth,progression);
            var portrait=Picture(modal.transform.Find("Panel"),new Vector2(.72f,.68f),new Vector2(.9f,.82f),"Hero");portrait.gameObject.name="GrowthPortrait";
        }
        public void Notify(string message){toast.text=message;toast.font=LocalizationService.Font;toast.gameObject.SetActive(true);toastUntil=Time.unscaledTime+4;}
        public void ShowFatalError()
        {
            ShowModal("load_blocked","load_blocked_body",new[]{("retry_load",(Action)(()=>UnityEngine.SceneManagement.SceneManager.LoadScene("Main")))});
        }
        public void ShowWelcome()
        {
            ShowModal("welcome_title","welcome_body",new[]{("connect_health",(Action)(()=>{game.CompleteOnboarding();ShowHealthExplanation();})),("start_later",(Action)(()=>{game.CompleteOnboarding();CloseModal();}))});
        }
        public void ShowHealthExplanation()
        {
            ShowModal("connect_health","health_explanation",new[]{("agree_connect",(Action)(()=>{CloseModal();game.ConnectHealth();})),("start_later",(Action)CloseModal),("privacy",(Action)ShowPrivacy)});
        }
        public void ShowPrivacy(){ShowModal("privacy","privacy_body",new[]{("close",(Action)CloseModal)});}
        public void DismissModal()=>CloseModal();
        public void ShowOffline(){ShowModal("offline_title","offline_detail",new[]{("claim",(Action)(()=>{game.ClaimOffline();CloseModal();})),("close",(Action)CloseModal)});}
        private void CloseModal(){if(modal!=null){UnityEngine.Object.Destroy(modal);modal=null;}}
        private void ShowModal(string title,string body,(string,Action)[] actions)
        {
            CloseModal();var shade=Box("Modal",root,Vector2.zero,Vector2.one,new Color(.03f,.08f,.05f,.75f),false);modal=shade.gameObject;
            var panel=Box("Panel",shade.transform,new Vector2(.055f,.16f),new Vector2(.945f,.85f),Surface);
            Label(panel.transform,new Vector2(.07f,.82f),new Vector2(.93f,.96f),25,Ink).text=T(title);
            Label(panel.transform,new Vector2(.07f,.38f),new Vector2(.93f,.81f),16,Muted).text=body=="offline_detail"?T(body,game.Data.PendingOfflineGold,game.Balance.MaxOfflineHours):T(body);
            for(int i=0;i<actions.Length;i++){var action=actions[i];float y=.25f-i*.105f;Button(panel.transform,new Vector2(.07f,y),new Vector2(.93f,y+.085f),action.Item1,action.Item2,i==0?Green:C("E6EADF"),i==0?Color.white:Ink,16);}
        }
        private static string RegionArt(string id)=>id=="ruins"||id=="frost"||id=="volcano"?char.ToUpperInvariant(id[0])+id.Substring(1):"Forest";
        public static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var color);return color;}
        public static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=min;t.anchorMax=max;t.offsetMin=t.offsetMax=Vector2.zero;return t;
        }
        public static Image Box(string name,Transform parent,Vector2 min,Vector2 max,Color color,bool round=true)
        {
            var image=Rect(name,parent,min,max).gameObject.AddComponent<Image>();image.color=color;
            if(round){image.sprite=Rounded();image.type=Image.Type.Sliced;}return image;
        }
        public static Text Label(Transform parent,Vector2 min,Vector2 max,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var text=Rect("Text",parent,min,max).gameObject.AddComponent<Text>();text.font=LocalizationService.Font;text.text="";text.fontSize=size;text.color=color;text.alignment=align;
            text.raycastTarget=false;text.resizeTextForBestFit=true;text.resizeTextMinSize=Math.Max(10,size-4);text.resizeTextMaxSize=size;return text;
        }
        public static Button Button(Transform parent,Vector2 min,Vector2 max,string key,Action action,Color bg,Color fg,int size=16)
        {
            var image=Box("Button_"+key,parent,min,max,bg);var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.pressedColor=new Color(.8f,.86f,.8f);colors.disabledColor=new Color(.65f,.65f,.65f,.6f);button.colors=colors;
            Label(image.transform,new Vector2(.035f,.03f),new Vector2(.965f,.97f),size,fg,TextAnchor.MiddleCenter).text=string.IsNullOrEmpty(key)?"":T(key);
            button.onClick.AddListener(()=>action());return button;
        }
        private static void Remove(GameObject target){if(Application.isPlaying)UnityEngine.Object.Destroy(target);else UnityEngine.Object.DestroyImmediate(target);}
        private static Sprite Rounded()=>LoadSprite("UiRounded");
        public static Sprite LoadSprite(string name)=>Resources.Load<Sprite>("AdventureArt/"+name);
        private static Image Picture(Transform parent,Vector2 min,Vector2 max,string asset){var image=Box(asset,parent,min,max,Color.white,false);image.sprite=LoadSprite(asset);image.preserveAspect=true;image.raycastTarget=false;return image;}
        private static Image Bar(Transform parent,Vector2 min,Vector2 max,Color color)
        {
            var bg=Box("Bar",parent,min,max,C("DCE3D6"));var fill=Box("Fill",bg.transform,Vector2.zero,Vector2.one,color,false);
            if(white==null)white=LoadSprite("UiWhite");
            fill.sprite=white;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;return fill;
        }
        private static Image Icon(Transform parent,Vector2 min,Vector2 max,string kind,Color color)
        {
            var image=Box("Icon",parent,min,max,color,false);image.sprite=LoadSprite("Icon-"+kind);image.preserveAspect=true;image.raycastTarget=false;return image;
        }
    }
}
