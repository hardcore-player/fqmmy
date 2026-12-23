using System;
using System.IO;
using System.Globalization;
using GunArmy;
using UnityEngine;
var rows=File.ReadAllLines(Path.Combine(Application.dataPath,"../Tools/GunArmy/Step9Health.csv"));
if(rows.Length!=201)throw new Exception("fixture length");
for(int s=1;s<=200;s++){
 var p=GunArmyLevelDesign.GetPlan(s);
 var r=rows[s].Split(',');
 double speed=GunArmyLevelDesign.GruntSpeed*GunArmyEnemy.GlobalMoveSpeedMultiplier*GunArmyLevelDesign.WaveSpeedScale(s);
 double hp(GunArmyEnemyBalanceClass c)=>GunArmyLevelDesign.EnemyHealth(s,c);
 double[] actual={s,p.NormalCount-p.AssaultCount,p.AssaultCount,p.WeightCount,p.BossCount,
 hp(GunArmyEnemyBalanceClass.Normal),hp(GunArmyEnemyBalanceClass.Assault),hp(GunArmyEnemyBalanceClass.Weight),
 hp(GunArmyEnemyBalanceClass.Boss1),speed,speed*GunArmyLevelDesign.AssaultSpeedScale,speed*GunArmyLevelDesign.HeavySpeedScale,speed*GunArmyLevelDesign.BossSpeedRatio(s)};
 for(int i=0;i<actual.Length;i++)
 if(Math.Abs(actual[i]-double.Parse(r[i],CultureInfo.InvariantCulture))>(i>=9?.000051:0))
 throw new Exception($"Wave {s} field {i} got {actual[i]} expected {r[i]}");
 if(hp(GunArmyEnemyBalanceClass.Boss2)!=actual[8])throw new Exception("boss "+s);
}
if(Application.isPlaying && GunArmyBalanceConfig.LoadOrCreateRuntimeDefault()!=GunArmyBalanceConfig.LoadOrCreateRuntimeDefault())throw new Exception("duplicate config");
return "PASS 200 waves | "+GunArmyEconomyBaseline.Check()+" | "+GunArmyRebirthChecks.Check()+" | "+GunArmySaveChecks.Check()+" | "+GunArmyQualityChecks.Check()+" | "+GunArmyStarterChecks.Check()+" | "+GunArmyPurchaseChecks.Check();
