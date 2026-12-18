using System;
using System.IO;
using System.Text;
using System.Globalization;
using GunArmy;
using C = GunArmy.GunArmyEnemyBalanceClass;

// Run with unity command script eval --file Tools/GunArmy/MonsterBaseline.cs
// Read-only with respect to gameplay. No scene, RNG, save or pool access.
var table = new StringBuilder("关卡,普通数,重装数,Boss数,普通血量,重装血量,Boss单只血量,普通参考速度,重装参考速度,Boss参考速度,计划总血量,标准金币,逐只掉落合计,失败条件,参考秒伤下限,参考秒伤上限,批次,批间隔,单位间隔,目标最短秒,目标最长秒,Boss类型,设计标准秒伤\r\n");
var method = typeof(GunArmyEnemy).GetMethod("GetArchetype",System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
object[] args0 = {EnemyType.Grunt,null,null,null,null,null};
method.Invoke(null,args0);
float speed0=(float)args0[5]*GunArmyEnemy.GlobalMoveSpeedMultiplier;
if (GunArmyLevelDesign.MaximumLevel!=200 || (float)args0[5]!=2.05f) throw new Exception("Recheck Spawn and level bounds");
for(int s=1;s<=200;s++){
    var p=GunArmyLevelDesign.GetPlan(s);
    var boss=p.UsesBoss2Health ? C.Boss2 : C.Boss1;
    double a=GunArmyLevelDesign.EnemyHealth(s,C.Normal), w=GunArmyLevelDesign.EnemyHealth(s,C.Weight), b=GunArmyLevelDesign.EnemyHealth(s,boss);
    double total=a*p.NormalCount+w*p.WeightCount+b*p.BossCount;
    long gold=0;
    foreach(var kind in new[]{C.Normal,C.Weight,boss}){
        int count=kind==C.Normal?p.NormalCount:kind==C.Weight?p.WeightCount:p.BossCount;
        for(int j=0;j<count;j++) gold=checked(gold+GunArmyEconomy.Drop(p,kind,j));
    }
    if(p.Level!=s || p.NormalCount<=0 || p.WeightCount<0 || p.BossCount<1 || p.BossCount>2 ||
       !(total>0 && total<double.MaxValue) || gold!=GunArmyEconomy.Income(s) ||
       !(p.TargetDurationMax>=p.TargetDurationMin && p.TargetDurationMin>0)) throw new Exception("Invalid plan "+s);
    string titles=GunArmyLevelDesign.BossTitle(p.BossKindAt(0));
    if(p.BossCount==2) titles+="/"+GunArmyLevelDesign.BossTitle(p.BossKindAt(1));
    table.AppendFormat(CultureInfo.InvariantCulture,
      "{0},{1},{2},{3},{4:R},{5:R},{6:R},{7:F6},{8:F6},{9:F6},{10:R},{11},{12},任一怪触墙即失败重开,{13:F2},{14:F2},{15},{16},{17},{18},{19},{20},{21:R}\r\n",
      s,p.NormalCount,p.WeightCount,p.BossCount,a,w,b,speed0,2.05f*.65f*GunArmyEnemy.GlobalMoveSpeedMultiplier,
      2.05f*GunArmyLevelDesign.BossSpeedRatio(s)*GunArmyEnemy.GlobalMoveSpeedMultiplier,total,GunArmyEconomy.Income(s),gold,
      total/p.TargetDurationMax,total/p.TargetDurationMin,p.BatchCount,p.BatchInterval,p.UnitInterval,p.TargetDurationMin,p.TargetDurationMax,titles,GunArmyLevelDesign.StandardDps(s));
}
var dir=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"../../怪物设计V2"));
Directory.CreateDirectory(dir);
var file=Path.Combine(dir,"当前200关基线.csv");
if(File.Exists(file)) throw new IOException("Step 1 baseline is frozen. Use MonsterFormationChecks for the new roster.");
File.WriteAllText(file,table.ToString(),new UTF8Encoding(true));
return file;

