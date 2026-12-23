using System;
using System.IO;
using System.Text;
using GunArmy;
using C=GunArmy.GunArmyEnemyBalanceClass;
using D=GunArmy.GunArmyLevelDesign;

public static class MonsterFormationChecks
{
    public static void Main()
    {
        var folder=Path.GetFullPath("../怪物设计V2");
        var baseline=File.ReadAllLines(Path.Combine(folder,"当前200关基线.csv"));
        var model=File.ReadAllLines(Path.GetFullPath("Tools/GunArmy/Step9Health.csv"));
        var report=new StringBuilder("关卡,普通,突击,重装,Boss,总数,掉落,随机编制数\n");
        var rng=new Random(20261218);
        int waves=0,elites=0;
        for(int s=1;s<=200;s++){
            var p=D.GetPlan(s);
            var old=baseline[s].Split(',');
            var target=model[s].Split(',');
            void Check(bool ok,string reason){if(!ok)throw new Exception(s+" "+reason);}
            Check(p.NormalCount==Math.Round(int.Parse(old[1])*1.25) && p.NormalCount>0 &&
                p.WeightCount==int.Parse(old[2]) && p.BossCount==int.Parse(old[3]),"counts");
            Check(p.AssaultCount==int.Parse(target[2]) && p.NormalCount-p.AssaultCount==int.Parse(target[1]),"V2");
            Check(p.AssaultCount<=p.NormalCount*(s<6?0:s<20?8:s<60?12:15)/100,"cap");
            double normal=D.EnemyHealth(s,C.Normal);
            double heavyHp=D.EnemyHealth(s,C.Weight), assaultHp=D.EnemyHealth(s,C.Assault);
            Check(normal==long.Parse(target[5]) && heavyHp==long.Parse(target[7]) &&
                  assaultHp==long.Parse(target[6]),"V2 hp "+normal+"/"+assaultHp+"/"+heavyHp);
            Check(heavyHp==normal*3 && Math.Abs(assaultHp-normal*1.45)<=.500001,"hp");
            double bossHp=D.EnemyHealth(s,C.Boss1);
            Check(bossHp==long.Parse(target[8]) && normal*(p.NormalCount-p.AssaultCount)+
                  assaultHp*p.AssaultCount+heavyHp*p.WeightCount+bossHp*p.BossCount==long.Parse(target[13]),"V2 total");
            if(s==1 || s==200)
                Check(D.EnemyHealth(s==1?int.MinValue:int.MaxValue,C.Normal)==normal,"level clamp");
            int tier = s%20==0 ? 37 : s%10==0 ? 29 : s%5==0 ? 20 : 12;
            double perBoss = tier * (p.BossCount==2 ? .65 : 1);
            double speedRatio = s%20==0 ? .32 : s%10==0 ? .38 : s%5==0 ? .52 : .65;
            Check(Math.Abs(bossHp-normal*perBoss)<=.500001 && D.BossHealthRatio(s)==perBoss &&
                  D.EnemyHealth(s,C.Boss1)==D.EnemyHealth(s,C.Boss2),"boss health");
            Check(Math.Abs(D.BossSpeedRatio(s)-speedRatio)<.000001,"boss speed");
            Check(p.FrontUnitCount>=p.BatchCount && p.IsBossLevel,"boss escort");
            Check(Math.Abs(D.AssaultSpeedScale-1.18)<1e-6,"speed");
            if(p.AssaultCount>0)waves++;
            elites+=p.AssaultCount;
            long coins=0;
            for(int seed=0;seed<100;seed++){
                var roles=new C[p.FrontUnitCount];
                for(int j=p.NormalCount;j<roles.Length;j++)roles[j]=C.Weight;
                for(int j=roles.Length-1;j>0;j--){
                    int k=rng.Next(j+1);
                    var temp=roles[j]; roles[j]=roles[k]; roles[k]=temp;
                }
                var prior=(C[])roles.Clone();
                D.AssignAssaults(p,roles);
                int light=0,heavy=0,assault=0;
                coins=0;
                for(int j=0;j<roles.Length;j++){
                    var c=roles[j];
                    Check((prior[j]==C.Weight)==(c==C.Weight),"heavy");
                    if(c==C.Assault){
                        int id=D.FrontKind(s,j);
                        Check(id==1||id==3||id==8,"species");
                        assault++;
                    }
                    int index=c==C.Weight?heavy++:light++;
                    coins+=GunArmyEconomy.Drop(p,c,index);
                }
                Check(light==p.NormalCount && heavy==p.WeightCount && assault==p.AssaultCount,"roster");
                for(int j=0;j<p.BossCount;j++)coins+=GunArmyEconomy.Drop(p,p.UsesBoss2Health?C.Boss2:C.Boss1,j);
                Check(coins==long.Parse(old[11]) && coins==GunArmyEconomy.Income(s),"drops");
            }
            report.AppendLine($"{s},{p.NormalCount-p.AssaultCount},{p.AssaultCount},{p.WeightCount},{p.BossCount},{p.TotalPlannedCount},{coins},100");
        }
        File.WriteAllText(Path.Combine(folder,"第3步编制验证.csv"),report.ToString(),new UTF8Encoding(true));
        Console.WriteLine($"PASS 20000 formations, {waves} assault waves, {elites} assaults");
        Console.WriteLine(GunArmyDropChecks.Check());
    }
}
