const fs=require('fs')
const read=f=>fs.readFileSync('Assets/GunArmy/Scripts/GunArmy'+f+'.cs','utf8')
const part=src=>(a,b)=>{let i=src.indexOf(a),j=src.indexOf(b,i);if(i<0||j<i)throw Error(a);return src.slice(i,j)}
let a=part(read('Actors')),b=part(read('BalanceConfig'))
fs.writeFileSync('../怪物设计V2/UnitySpeedCheck.cs',`
using System;
using System.IO;
using System.Text;
using UnityEngine;
using GunArmyGame=GunArmy.GunArmyGame;
${b('public enum GunArmyEnemyBalanceClass','public readonly struct GunArmyLevelPlan')}
public class GunArmyLevelDesign{
public const int MaximumLevel=GunArmy.GunArmyLevelDesign.MaximumLevel;
${b('public const float GruntSpeed','public const double AssaultHealthScale')}
${b('public static float BossSpeedRatio','public const double PairedBossHealthScale')}
}
public class Probe{
${a('public const float GlobalMoveSpeedMultiplier','public EnemyType Type')}
public GunArmyEnemyBalanceClass BalanceClass;
public bool IsBoss,isDying,followsScheduledRoute;
public int spiritKind;
public float moveSpeed,distanceTravelled,spawnBottomOffset,HitRadius;
public class Point{public Vector3 position;}
public Point transform=new Point();
${a('private void ResetMovement','internal void AlignAboveViewport')}
${a('private bool AdvanceScheduledRoute','private void UpdateHitFeedback')}
public void Step(Camera c,Rect area,bool paused){
${a('if (isDying || GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)','movementFrameTimer -=').replace('GunArmyGame.Instance.IsPaused','paused')}
AdvanceScheduledRoute(c,area,1f/60);
}
public void Init(int s,int k){
isDying=false;IsBoss=k>=3;spiritKind=k==4?9:1;
BalanceClass=IsBoss?GunArmyEnemyBalanceClass.Boss1:k==1?GunArmyEnemyBalanceClass.Assault:k==2?GunArmyEnemyBalanceClass.Weight:GunArmyEnemyBalanceClass.Normal;
ResetMovement(s,2.05f*(IsBoss?GunArmyLevelDesign.BossSpeedRatio(s):1f),1f);
if(distanceTravelled!=0||spawnBottomOffset!=0||followsScheduledRoute)throw new Exception("reuse");
HitRadius=.5616f*(IsBoss?GunArmy.GunArmyLevelDesign.BossScale(s):1);
followsScheduledRoute=true; spawnBottomOffset=HitRadius+.2f;
}
}
var cam=Camera.main;
if(!GunArmyGame.TryGetVisibleAttackArea(cam,Screen.safeArea,out var area))throw new Exception("camera");
var pool=new UnityEngine.Pool.ObjectPool<Probe>(()=>new Probe());
var csv=new StringBuilder("关卡,类型,初始参考速度,入场首秒位移,战斗一秒位移,暂停一秒位移,恢复一秒位移,复用速度,战斗三秒位移\\n");
var labels=new[]{"普通","突击","重装","其他Boss","恶灵Boss"};
for(int s=1;s<=200;s++)for(int k=0;k<5;k++){
 var p=pool.Get();
 p.Init(s,k);
 double expected=1.23*(1+.30*(s-1)/199)*(k==0?1:k==1?1.18:k==2?.65:s%20==0?.32:s%10==0?.38:s%5==0?.52:.65);
 void Check(bool ok){if(!ok)throw new Exception(s+" "+k);}
 Check(Math.Abs(p.moveSpeed-expected)<.00001);
 p.Step(cam,area,false);
 float Second(bool paused){
 float y=p.transform.position.y;
 for(int i=0;i<60;i++)p.Step(cam,area,paused);
 return y-p.transform.position.y;
 }
 float entry=Second(false);
 if(k==3)Second(false);
 float combat=Second(false),stop=Second(true),resume=Second(false),last=Second(false);
 Check(stop==0 && Math.Abs(combat-resume)<.0001 && Math.Abs(last-combat)<.0001 && combat>0);
 if(k!=3)Check(Math.Abs(entry-combat)<.0001);
 float initial=p.moveSpeed;
 pool.Release(p);
 var reused=pool.Get();
 Check(object.ReferenceEquals(p,reused));
 reused.Init(201-s,(k+1)%5);
 reused.Init(s,k);
 Check(initial==reused.moveSpeed);
 csv.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6}\\n",s,labels[k],initial,entry,combat,stop,resume,reused.moveSpeed,combat+resume+last);
 pool.Release(reused);
}
File.WriteAllText(Path.Combine(Application.dataPath,"../../怪物设计V2/第4步位移.csv"),csv.ToString(),new UTF8Encoding(true));
return "PASS 1000 motion probes";
`)

