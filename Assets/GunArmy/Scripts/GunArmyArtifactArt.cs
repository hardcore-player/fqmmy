using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    // Generated from the delivered PNGs by _qa/import_combat_art.py.
    // Catalog indices map art only; serialized WeaponType values are unchanged.
    public static class GunArmyArtifactArt
    {
        public static readonly string[] WeaponNames = { "桃木剑", "镇邪符", "铜钱剑", "三清铃", "五帝钱", "雷击枣木", "咒魂笔", "御风符", "八卦镜", "玉箫", "碧玉笛", "紫金铃", "七星剑", "斩妖刀", "驱邪剑", "照妖镜", "八卦旗", "定风珠", "火尖枪", "五雷令", "天雷鼓", "离火盘", "封妖印", "镇魂幡", "九幽灯", "七星灯", "风火轮", "龙鳞鞭", "罗天网", "炼妖壶", "紫金葫芦", "星斗盘", "九转环", "天罡印", "玄天印", "昆仑镜", "太极图", "太乙神雷", "太虚塔", "无极扇" };
        public static readonly string[] EnemyNames = { "小幽灵", "怨灵", "灯笼鬼", "纸扎童子", "僵尸", "独眼伞妖", "缚魂稻草人", "裂口娃娃", "铜铃尸卫", "恶灵BOSS" };
        public static readonly int[] AttackFrameCounts = { 5, 4, 5, 0, 0, 5, 0, 4, 4, 0, 0, 5, 5, 5, 5, 4, 5, 4, 5, 5, 5, 5, 4, 5, 5, 5, 5, 5, 5, 5, 4, 5, 5, 4, 4, 4, 4, 5, 5, 4 };
        private static readonly float[][] EnemyDurations = { new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.130f, 0.130f, 0.140f, 0.130f, 0.130f, 0.140f }, new float[] { 0.130f, 0.130f, 0.140f, 0.130f, 0.130f, 0.140f }, new float[] { 0.130f, 0.130f, 0.140f, 0.130f, 0.130f, 0.140f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f }, new float[] { 0.200f, 0.200f, 0.200f, 0.200f, 0.200f, 0.200f } };
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Vector4> Bounds = new Dictionary<string, Vector4>
        {
            { "Weapons/Artifacts/00/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/00/attack_00", new Vector4(0.32812500f, 0.16015620f, 0.81250000f, 0.79296880f) },
            { "Weapons/Artifacts/00/attack_01", new Vector4(0.35546880f, 0.16210940f, 0.85351560f, 0.76562500f) },
            { "Weapons/Artifacts/00/attack_02", new Vector4(0.17187500f, 0.15429690f, 0.58203120f, 0.87109380f) },
            { "Weapons/Artifacts/00/attack_03", new Vector4(0.12304690f, 0.15625000f, 0.56250000f, 0.84765620f) },
            { "Weapons/Artifacts/00/attack_04", new Vector4(0.13671880f, 0.15429690f, 0.55664060f, 0.85937500f) },
            { "Weapons/Artifacts/01/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/01/attack_00", new Vector4(0.33593750f, 0.23632810f, 0.66406250f, 0.62890620f) },
            { "Weapons/Artifacts/01/attack_01", new Vector4(0.33593750f, 0.25000000f, 0.66406250f, 0.64257810f) },
            { "Weapons/Artifacts/01/attack_02", new Vector4(0.33593750f, 0.28320310f, 0.66406250f, 0.67578120f) },
            { "Weapons/Artifacts/01/attack_03", new Vector4(0.33593750f, 0.25000000f, 0.66406250f, 0.64257810f) },
            { "Weapons/Artifacts/02/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/02/attack_00", new Vector4(0.42187500f, 0.15429690f, 0.81445310f, 0.79101560f) },
            { "Weapons/Artifacts/02/attack_01", new Vector4(0.41796880f, 0.15820310f, 0.85546880f, 0.76367190f) },
            { "Weapons/Artifacts/02/attack_02", new Vector4(0.35937500f, 0.14453120f, 0.61914060f, 0.86718750f) },
            { "Weapons/Artifacts/02/attack_03", new Vector4(0.28710940f, 0.14843750f, 0.58203120f, 0.84375000f) },
            { "Weapons/Artifacts/02/attack_04", new Vector4(0.33203120f, 0.14843750f, 0.59570310f, 0.85742190f) },
            { "Weapons/Artifacts/03/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/04/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/05/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/05/attack_00", new Vector4(0.44531250f, 0.16601560f, 0.91210940f, 0.78515620f) },
            { "Weapons/Artifacts/05/attack_01", new Vector4(0.43945310f, 0.16992190f, 0.95117190f, 0.75390620f) },
            { "Weapons/Artifacts/05/attack_02", new Vector4(0.43164060f, 0.15234380f, 0.65429690f, 0.87695310f) },
            { "Weapons/Artifacts/05/attack_03", new Vector4(0.29492190f, 0.15429690f, 0.54101560f, 0.87109380f) },
            { "Weapons/Artifacts/05/attack_04", new Vector4(0.33984380f, 0.15234380f, 0.56445310f, 0.87304690f) },
            { "Weapons/Artifacts/06/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/07/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/07/attack_00", new Vector4(0.29101560f, 0.15625000f, 0.70898440f, 0.62890620f) },
            { "Weapons/Artifacts/07/attack_01", new Vector4(0.29101560f, 0.16992190f, 0.70898440f, 0.64257810f) },
            { "Weapons/Artifacts/07/attack_02", new Vector4(0.29101560f, 0.20312500f, 0.70898440f, 0.67578120f) },
            { "Weapons/Artifacts/07/attack_03", new Vector4(0.29101560f, 0.16992190f, 0.70898440f, 0.64257810f) },
            { "Weapons/Artifacts/08/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/08/attack_00", new Vector4(0.28710940f, 0.15234380f, 0.71093750f, 0.62890620f) },
            { "Weapons/Artifacts/08/attack_01", new Vector4(0.28710940f, 0.16601560f, 0.71093750f, 0.64257810f) },
            { "Weapons/Artifacts/08/attack_02", new Vector4(0.28710940f, 0.19921880f, 0.71093750f, 0.67578120f) },
            { "Weapons/Artifacts/08/attack_03", new Vector4(0.28710940f, 0.16601560f, 0.71093750f, 0.64257810f) },
            { "Weapons/Artifacts/09/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/10/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/11/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/11/attack_00", new Vector4(0.31250000f, 0.31250000f, 0.68750000f, 0.62890620f) },
            { "Weapons/Artifacts/11/attack_01", new Vector4(0.30664060f, 0.31250000f, 0.68164060f, 0.62890620f) },
            { "Weapons/Artifacts/11/attack_02", new Vector4(0.31835940f, 0.31445310f, 0.69335940f, 0.63085940f) },
            { "Weapons/Artifacts/11/attack_03", new Vector4(0.30859380f, 0.31054690f, 0.68359380f, 0.62695310f) },
            { "Weapons/Artifacts/11/attack_04", new Vector4(0.31445310f, 0.31250000f, 0.68945310f, 0.62890620f) },
            { "Weapons/Artifacts/12/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/12/attack_00", new Vector4(0.37304690f, 0.14843750f, 0.80468750f, 0.79492190f) },
            { "Weapons/Artifacts/12/attack_01", new Vector4(0.38281250f, 0.15234380f, 0.85156250f, 0.76562500f) },
            { "Weapons/Artifacts/12/attack_02", new Vector4(0.27539060f, 0.13867190f, 0.58593750f, 0.87304690f) },
            { "Weapons/Artifacts/12/attack_03", new Vector4(0.24218750f, 0.13867190f, 0.56250000f, 0.84765620f) },
            { "Weapons/Artifacts/12/attack_04", new Vector4(0.25195310f, 0.13671880f, 0.57031250f, 0.86132810f) },
            { "Weapons/Artifacts/13/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/13/attack_00", new Vector4(0.41601560f, 0.15625000f, 0.80859380f, 0.78906250f) },
            { "Weapons/Artifacts/13/attack_01", new Vector4(0.41210940f, 0.16015620f, 0.85546880f, 0.76171880f) },
            { "Weapons/Artifacts/13/attack_02", new Vector4(0.37695310f, 0.14648440f, 0.55664060f, 0.86718750f) },
            { "Weapons/Artifacts/13/attack_03", new Vector4(0.27148440f, 0.14648440f, 0.56054690f, 0.84570310f) },
            { "Weapons/Artifacts/13/attack_04", new Vector4(0.30664060f, 0.14843750f, 0.55664060f, 0.85937500f) },
            { "Weapons/Artifacts/14/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/14/attack_00", new Vector4(0.42187500f, 0.15625000f, 0.80664060f, 0.79492190f) },
            { "Weapons/Artifacts/14/attack_01", new Vector4(0.41796880f, 0.15820310f, 0.85351560f, 0.76757810f) },
            { "Weapons/Artifacts/14/attack_02", new Vector4(0.38867190f, 0.14648440f, 0.59960940f, 0.87304690f) },
            { "Weapons/Artifacts/14/attack_03", new Vector4(0.31835940f, 0.15039060f, 0.56835940f, 0.84960940f) },
            { "Weapons/Artifacts/14/attack_04", new Vector4(0.36132810f, 0.14648440f, 0.58007810f, 0.86132810f) },
            { "Weapons/Artifacts/15/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/15/attack_00", new Vector4(0.33789060f, 0.14257810f, 0.66210940f, 0.62890620f) },
            { "Weapons/Artifacts/15/attack_01", new Vector4(0.33789060f, 0.15625000f, 0.66210940f, 0.64257810f) },
            { "Weapons/Artifacts/15/attack_02", new Vector4(0.33789060f, 0.18945310f, 0.66210940f, 0.67578120f) },
            { "Weapons/Artifacts/15/attack_03", new Vector4(0.33789060f, 0.15625000f, 0.66210940f, 0.64257810f) },
            { "Weapons/Artifacts/16/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/16/attack_00", new Vector4(0.32226560f, 0.10546880f, 0.67773440f, 0.62890620f) },
            { "Weapons/Artifacts/16/attack_01", new Vector4(0.31640620f, 0.10546880f, 0.67187500f, 0.62890620f) },
            { "Weapons/Artifacts/16/attack_02", new Vector4(0.32812500f, 0.10742190f, 0.68359380f, 0.63085940f) },
            { "Weapons/Artifacts/16/attack_03", new Vector4(0.31835940f, 0.10351560f, 0.67382810f, 0.62695310f) },
            { "Weapons/Artifacts/16/attack_04", new Vector4(0.32421880f, 0.10546880f, 0.67968750f, 0.62890620f) },
            { "Weapons/Artifacts/17/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/17/attack_00", new Vector4(0.25000000f, 0.06250000f, 0.75000000f, 0.62890620f) },
            { "Weapons/Artifacts/17/attack_01", new Vector4(0.25000000f, 0.07617188f, 0.75000000f, 0.64257810f) },
            { "Weapons/Artifacts/17/attack_02", new Vector4(0.25000000f, 0.10937500f, 0.75000000f, 0.67578120f) },
            { "Weapons/Artifacts/17/attack_03", new Vector4(0.25000000f, 0.07617188f, 0.75000000f, 0.64257810f) },
            { "Weapons/Artifacts/18/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/18/attack_00", new Vector4(0.39843750f, 0.07617188f, 0.79687500f, 0.75585940f) },
            { "Weapons/Artifacts/18/attack_01", new Vector4(0.38671880f, 0.08593750f, 0.83984380f, 0.72851560f) },
            { "Weapons/Artifacts/18/attack_02", new Vector4(0.42773440f, 0.05078125f, 0.68750000f, 0.83593750f) },
            { "Weapons/Artifacts/18/attack_03", new Vector4(0.33007810f, 0.05664062f, 0.63671880f, 0.81640620f) },
            { "Weapons/Artifacts/18/attack_04", new Vector4(0.36132810f, 0.05273438f, 0.65429690f, 0.82617190f) },
            { "Weapons/Artifacts/19/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/19/attack_00", new Vector4(0.28515620f, 0.06250000f, 0.71289060f, 0.62890620f) },
            { "Weapons/Artifacts/19/attack_01", new Vector4(0.27929690f, 0.06250000f, 0.70703120f, 0.62890620f) },
            { "Weapons/Artifacts/19/attack_02", new Vector4(0.29101560f, 0.06445312f, 0.71875000f, 0.63085940f) },
            { "Weapons/Artifacts/19/attack_03", new Vector4(0.28125000f, 0.06054688f, 0.70898440f, 0.62695310f) },
            { "Weapons/Artifacts/19/attack_04", new Vector4(0.28710940f, 0.06250000f, 0.71484380f, 0.62890620f) },
            { "Weapons/Artifacts/20/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/20/attack_00", new Vector4(0.24804690f, 0.06250000f, 0.75000000f, 0.62890620f) },
            { "Weapons/Artifacts/20/attack_01", new Vector4(0.24218750f, 0.06250000f, 0.74414060f, 0.62890620f) },
            { "Weapons/Artifacts/20/attack_02", new Vector4(0.25390620f, 0.06445312f, 0.75585940f, 0.63085940f) },
            { "Weapons/Artifacts/20/attack_03", new Vector4(0.24414060f, 0.06054688f, 0.74609380f, 0.62695310f) },
            { "Weapons/Artifacts/20/attack_04", new Vector4(0.25000000f, 0.06250000f, 0.75195310f, 0.62890620f) },
            { "Weapons/Artifacts/21/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/21/attack_00", new Vector4(0.24609380f, 0.36718750f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/21/attack_01", new Vector4(0.24023440f, 0.36718750f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/21/attack_02", new Vector4(0.25195310f, 0.36914060f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/21/attack_03", new Vector4(0.24218750f, 0.36523440f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/21/attack_04", new Vector4(0.24804690f, 0.36718750f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/22/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/22/attack_00", new Vector4(0.29101560f, 0.14453120f, 0.70898440f, 0.62890620f) },
            { "Weapons/Artifacts/22/attack_01", new Vector4(0.29101560f, 0.15820310f, 0.70898440f, 0.64257810f) },
            { "Weapons/Artifacts/22/attack_02", new Vector4(0.29101560f, 0.19140620f, 0.70898440f, 0.67578120f) },
            { "Weapons/Artifacts/22/attack_03", new Vector4(0.29101560f, 0.15820310f, 0.70898440f, 0.64257810f) },
            { "Weapons/Artifacts/23/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/23/attack_00", new Vector4(0.35156250f, 0.06250000f, 0.64648440f, 0.62890620f) },
            { "Weapons/Artifacts/23/attack_01", new Vector4(0.34570310f, 0.06250000f, 0.64062500f, 0.62890620f) },
            { "Weapons/Artifacts/23/attack_02", new Vector4(0.35742190f, 0.06445312f, 0.65234380f, 0.63085940f) },
            { "Weapons/Artifacts/23/attack_03", new Vector4(0.34765620f, 0.06054688f, 0.64257810f, 0.62695310f) },
            { "Weapons/Artifacts/23/attack_04", new Vector4(0.35351560f, 0.06250000f, 0.64843750f, 0.62890620f) },
            { "Weapons/Artifacts/24/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/24/attack_00", new Vector4(0.31445310f, 0.13085940f, 0.68359380f, 0.62890620f) },
            { "Weapons/Artifacts/24/attack_01", new Vector4(0.30859380f, 0.13085940f, 0.67773440f, 0.62890620f) },
            { "Weapons/Artifacts/24/attack_02", new Vector4(0.32031250f, 0.13281250f, 0.68945310f, 0.63085940f) },
            { "Weapons/Artifacts/24/attack_03", new Vector4(0.31054690f, 0.12890620f, 0.67968750f, 0.62695310f) },
            { "Weapons/Artifacts/24/attack_04", new Vector4(0.31640620f, 0.13085940f, 0.68554690f, 0.62890620f) },
            { "Weapons/Artifacts/25/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/25/attack_00", new Vector4(0.24609380f, 0.24414060f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/25/attack_01", new Vector4(0.24023440f, 0.24414060f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/25/attack_02", new Vector4(0.25195310f, 0.24609380f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/25/attack_03", new Vector4(0.24218750f, 0.24218750f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/25/attack_04", new Vector4(0.24804690f, 0.24414060f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/26/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/26/attack_00", new Vector4(0.24609380f, 0.25000000f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/26/attack_01", new Vector4(0.24023440f, 0.25000000f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/26/attack_02", new Vector4(0.25195310f, 0.25195310f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/26/attack_03", new Vector4(0.24218750f, 0.24804690f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/26/attack_04", new Vector4(0.24804690f, 0.25000000f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/27/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/27/attack_00", new Vector4(0.24609380f, 0.09570312f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/27/attack_01", new Vector4(0.24023440f, 0.09570312f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/27/attack_02", new Vector4(0.25195310f, 0.09765625f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/27/attack_03", new Vector4(0.24218750f, 0.09375000f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/27/attack_04", new Vector4(0.24804690f, 0.09570312f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/28/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/28/attack_00", new Vector4(0.24609380f, 0.10156250f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/28/attack_01", new Vector4(0.24023440f, 0.10156250f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/28/attack_02", new Vector4(0.25195310f, 0.10351560f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/28/attack_03", new Vector4(0.24218750f, 0.09960938f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/28/attack_04", new Vector4(0.24804690f, 0.10156250f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/29/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/29/attack_00", new Vector4(0.24609380f, 0.13671880f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/29/attack_01", new Vector4(0.24023440f, 0.13671880f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/29/attack_02", new Vector4(0.25195310f, 0.13867190f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/29/attack_03", new Vector4(0.24218750f, 0.13476560f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/29/attack_04", new Vector4(0.24804690f, 0.13671880f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/30/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/30/attack_00", new Vector4(0.25195310f, 0.06250000f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/30/attack_01", new Vector4(0.25195310f, 0.07617188f, 0.74804690f, 0.64257810f) },
            { "Weapons/Artifacts/30/attack_02", new Vector4(0.25195310f, 0.10937500f, 0.74804690f, 0.67578120f) },
            { "Weapons/Artifacts/30/attack_03", new Vector4(0.25195310f, 0.07617188f, 0.74804690f, 0.64257810f) },
            { "Weapons/Artifacts/31/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/31/attack_00", new Vector4(0.24609380f, 0.16796880f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/31/attack_01", new Vector4(0.24023440f, 0.16796880f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/31/attack_02", new Vector4(0.25195310f, 0.16992190f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/31/attack_03", new Vector4(0.24218750f, 0.16601560f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/31/attack_04", new Vector4(0.24804690f, 0.16796880f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/32/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/32/attack_00", new Vector4(0.24609380f, 0.23437500f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/32/attack_01", new Vector4(0.24023440f, 0.23437500f, 0.74804690f, 0.62890620f) },
            { "Weapons/Artifacts/32/attack_02", new Vector4(0.25195310f, 0.23632810f, 0.75976560f, 0.63085940f) },
            { "Weapons/Artifacts/32/attack_03", new Vector4(0.24218750f, 0.23242190f, 0.75000000f, 0.62695310f) },
            { "Weapons/Artifacts/32/attack_04", new Vector4(0.24804690f, 0.23437500f, 0.75585940f, 0.62890620f) },
            { "Weapons/Artifacts/33/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/33/attack_00", new Vector4(0.24609380f, 0.06835938f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/33/attack_01", new Vector4(0.24609380f, 0.08203125f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/33/attack_02", new Vector4(0.24609380f, 0.11523440f, 0.75390620f, 0.67578120f) },
            { "Weapons/Artifacts/33/attack_03", new Vector4(0.24609380f, 0.08203125f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/34/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/34/attack_00", new Vector4(0.24609380f, 0.10156250f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/34/attack_01", new Vector4(0.24609380f, 0.11523440f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/34/attack_02", new Vector4(0.24609380f, 0.14843750f, 0.75390620f, 0.67578120f) },
            { "Weapons/Artifacts/34/attack_03", new Vector4(0.24609380f, 0.11523440f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/35/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/35/attack_00", new Vector4(0.24609380f, 0.07226562f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/35/attack_01", new Vector4(0.24609380f, 0.08593750f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/35/attack_02", new Vector4(0.24609380f, 0.11914060f, 0.75390620f, 0.67578120f) },
            { "Weapons/Artifacts/35/attack_03", new Vector4(0.24609380f, 0.08593750f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/36/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/36/attack_00", new Vector4(0.24609380f, 0.27929690f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/36/attack_01", new Vector4(0.24609380f, 0.29296880f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/36/attack_02", new Vector4(0.24609380f, 0.32617190f, 0.75390620f, 0.67578120f) },
            { "Weapons/Artifacts/36/attack_03", new Vector4(0.24609380f, 0.29296880f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/37/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/37/attack_00", new Vector4(0.26367190f, 0.06250000f, 0.73632810f, 0.62890620f) },
            { "Weapons/Artifacts/37/attack_01", new Vector4(0.25781250f, 0.06250000f, 0.73046880f, 0.62890620f) },
            { "Weapons/Artifacts/37/attack_02", new Vector4(0.26953120f, 0.06445312f, 0.74218750f, 0.63085940f) },
            { "Weapons/Artifacts/37/attack_03", new Vector4(0.25976560f, 0.06054688f, 0.73242190f, 0.62695310f) },
            { "Weapons/Artifacts/37/attack_04", new Vector4(0.26562500f, 0.06250000f, 0.73828120f, 0.62890620f) },
            { "Weapons/Artifacts/38/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/38/attack_00", new Vector4(0.33007810f, 0.06445312f, 0.66796880f, 0.62890620f) },
            { "Weapons/Artifacts/38/attack_01", new Vector4(0.32421880f, 0.06445312f, 0.66210940f, 0.62890620f) },
            { "Weapons/Artifacts/38/attack_02", new Vector4(0.33593750f, 0.06640625f, 0.67382810f, 0.63085940f) },
            { "Weapons/Artifacts/38/attack_03", new Vector4(0.32617190f, 0.06250000f, 0.66406250f, 0.62695310f) },
            { "Weapons/Artifacts/38/attack_04", new Vector4(0.33203120f, 0.06445312f, 0.66992190f, 0.62890620f) },
            { "Weapons/Artifacts/39/idle", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Weapons/Artifacts/39/attack_00", new Vector4(0.24609380f, 0.17773440f, 0.75390620f, 0.62890620f) },
            { "Weapons/Artifacts/39/attack_01", new Vector4(0.24609380f, 0.19140620f, 0.75390620f, 0.64257810f) },
            { "Weapons/Artifacts/39/attack_02", new Vector4(0.24609380f, 0.22460940f, 0.75390620f, 0.67578120f) },
            { "Weapons/Artifacts/39/attack_03", new Vector4(0.24609380f, 0.19140620f, 0.75390620f, 0.64257810f) },
            { "Enemies/Spirits/00/walk_00", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/00/walk_01", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/00/walk_02", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/00/walk_03", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/00/walk_04", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/00/walk_05", new Vector4(0.00000000f, 0.00000000f, 0.99804690f, 1.00000000f) },
            { "Enemies/Spirits/01/walk_00", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 0.96875000f) },
            { "Enemies/Spirits/01/walk_01", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 0.98242190f) },
            { "Enemies/Spirits/01/walk_02", new Vector4(0.00000000f, 0.00000000f, 0.96875000f, 0.98046880f) },
            { "Enemies/Spirits/01/walk_03", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/01/walk_04", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/01/walk_05", new Vector4(0.00000000f, 0.00000000f, 0.97656250f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_00", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_01", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_02", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_03", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_04", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/02/walk_05", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/03/walk_00", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/03/walk_01", new Vector4(0.00195313f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/03/walk_02", new Vector4(0.00000000f, 0.00000000f, 0.96875000f, 0.97460940f) },
            { "Enemies/Spirits/03/walk_03", new Vector4(0.00000000f, 0.03906250f, 0.99609380f, 1.00000000f) },
            { "Enemies/Spirits/03/walk_04", new Vector4(0.00976563f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/03/walk_05", new Vector4(0.00000000f, 0.06250000f, 0.96093750f, 1.00000000f) },
            { "Enemies/Spirits/04/walk_00", new Vector4(0.33007810f, 0.11328120f, 0.66992190f, 0.71093750f) },
            { "Enemies/Spirits/04/walk_01", new Vector4(0.34960940f, 0.11328120f, 0.65234380f, 0.81640620f) },
            { "Enemies/Spirits/04/walk_02", new Vector4(0.34960940f, 0.14453120f, 0.65234380f, 0.84765620f) },
            { "Enemies/Spirits/04/walk_03", new Vector4(0.34960940f, 0.16601560f, 0.65234380f, 0.86914060f) },
            { "Enemies/Spirits/04/walk_04", new Vector4(0.34960940f, 0.14453120f, 0.65234380f, 0.84765620f) },
            { "Enemies/Spirits/04/walk_05", new Vector4(0.34960940f, 0.12109380f, 0.65234380f, 0.82421880f) },
            { "Enemies/Spirits/05/walk_00", new Vector4(0.20898440f, 0.11328120f, 0.79101560f, 0.71093750f) },
            { "Enemies/Spirits/05/walk_01", new Vector4(0.24023440f, 0.11328120f, 0.75976560f, 0.81640620f) },
            { "Enemies/Spirits/05/walk_02", new Vector4(0.24023440f, 0.14453120f, 0.75976560f, 0.84765620f) },
            { "Enemies/Spirits/05/walk_03", new Vector4(0.24023440f, 0.16601560f, 0.75976560f, 0.86914060f) },
            { "Enemies/Spirits/05/walk_04", new Vector4(0.24023440f, 0.14453120f, 0.75976560f, 0.84765620f) },
            { "Enemies/Spirits/05/walk_05", new Vector4(0.24023440f, 0.12109380f, 0.75976560f, 0.82421880f) },
            { "Enemies/Spirits/06/walk_00", new Vector4(0.17968750f, 0.11328120f, 0.82226560f, 0.71093750f) },
            { "Enemies/Spirits/06/walk_01", new Vector4(0.21289060f, 0.11328120f, 0.78710940f, 0.81640620f) },
            { "Enemies/Spirits/06/walk_02", new Vector4(0.21289060f, 0.14453120f, 0.78710940f, 0.84765620f) },
            { "Enemies/Spirits/06/walk_03", new Vector4(0.21289060f, 0.16601560f, 0.78710940f, 0.86914060f) },
            { "Enemies/Spirits/06/walk_04", new Vector4(0.21289060f, 0.14453120f, 0.78710940f, 0.84765620f) },
            { "Enemies/Spirits/06/walk_05", new Vector4(0.21289060f, 0.12109380f, 0.78710940f, 0.82421880f) },
            { "Enemies/Spirits/07/walk_00", new Vector4(0.08789062f, 0.00000000f, 0.95312500f, 1.00000000f) },
            { "Enemies/Spirits/07/walk_01", new Vector4(0.00976563f, 0.00000000f, 0.99218750f, 1.00000000f) },
            { "Enemies/Spirits/07/walk_02", new Vector4(0.04101562f, 0.00000000f, 1.00000000f, 0.97656250f) },
            { "Enemies/Spirits/07/walk_03", new Vector4(0.03320312f, 0.03125000f, 0.95312500f, 1.00000000f) },
            { "Enemies/Spirits/07/walk_04", new Vector4(0.00195313f, 0.00000000f, 0.99218750f, 1.00000000f) },
            { "Enemies/Spirits/07/walk_05", new Vector4(0.03320312f, 0.00000000f, 0.95703120f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_00", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_01", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_02", new Vector4(0.00000000f, 0.00000000f, 0.97265620f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_03", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_04", new Vector4(0.00000000f, 0.00000000f, 1.00000000f, 1.00000000f) },
            { "Enemies/Spirits/08/walk_05", new Vector4(0.00000000f, 0.03320312f, 0.99804690f, 1.00000000f) },
            { "Enemies/Spirits/09/walk_00", new Vector4(0.03515625f, 0.00000000f, 0.97460940f, 0.97265620f) },
            { "Enemies/Spirits/09/walk_01", new Vector4(0.00000000f, 0.00000000f, 0.99218750f, 0.98632810f) },
            { "Enemies/Spirits/09/walk_02", new Vector4(0.00976563f, 0.00000000f, 0.99804690f, 0.98242190f) },
            { "Enemies/Spirits/09/walk_03", new Vector4(0.02343750f, 0.00000000f, 0.97460940f, 1.00000000f) },
            { "Enemies/Spirits/09/walk_04", new Vector4(0.00000000f, 0.00000000f, 0.99218750f, 1.00000000f) },
            { "Enemies/Spirits/09/walk_05", new Vector4(0.00976563f, 0.00000000f, 0.99414060f, 1.00000000f) },
        };

        private static readonly int[] CatalogIds = { 0, 5, 2, 3, 1, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
                16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
                32, 33, 34, 35, 36, 37, 38, 39 };
        public static int CatalogIndex(WeaponType type)
        {
            // Do not access WeaponCatalog from its own static initialization.
            for (var i = 0; i < CatalogIds.Length; i++) if (CatalogIds[i] == (int)type) return i;
            return 0;
        }

        private static readonly HashSet<int> SharedReturnFrames = new HashSet<int>
            { 1, 7, 8, 15, 17, 22, 30, 33, 34, 35, 36, 39 };

        private static string EnemyPath(int kind, int frame)
        {
            if (frame == 4 && kind >= 4 && kind <= 6) frame = 2;
            return $"Enemies/Spirits/{kind:00}/walk_{frame:00}";
        }

        public static string WeaponPath(WeaponType type, int attackFrame = -1)
        {
            var i = CatalogIndex(type);
            if (attackFrame < 0 || AttackFrameCounts[i] == 0) return $"Weapons/Artifacts/{i:00}/idle";
            var frame = Mathf.Clamp(attackFrame, 0, AttackFrameCounts[i] - 1);
            // These animations return to the exact artwork of frame 1 on frame 3.
            if (frame == 3 && SharedReturnFrames.Contains(i)) frame = 1;
            return $"Weapons/Artifacts/{i:00}/attack_{frame:00}";
        }

        public static Sprite Load(string path)
        {
            if (!Cache.TryGetValue(path, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/" + path);
                Cache[path] = sprite;
            }
            return sprite;
        }

        public static Sprite WeaponIdle(WeaponType type) => Load(WeaponPath(type));
        public static Sprite WeaponFrame(WeaponType type, int frame) => Load(WeaponPath(type, frame));
        public static Sprite EnemyFrame(int kind, int frame) => Load(EnemyPath(kind, frame));
        public static float EnemyFrameDuration(int kind, int frame) => EnemyDurations[kind][frame];

        public static bool TryBounds(WeaponType type, Sprite sprite, out Vector2 minimum, out Vector2 maximum)
        {
            var path = WeaponPath(type);
            if (sprite != Load(path))
            {
                path = null;
                for (var frame = 0; frame < AttackFrameCounts[CatalogIndex(type)]; frame++)
                {
                    var key = WeaponPath(type, frame);
                    if (sprite == Load(key)) { path = key; break; }
                }
            }
            minimum = maximum = Vector2.zero;
            if (sprite == null || path == null || !Bounds.TryGetValue(path, out var b)) return false;
            minimum = new Vector2(b.x * sprite.rect.width - sprite.pivot.x,
                b.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit;
            maximum = new Vector2(b.z * sprite.rect.width - sprite.pivot.x,
                b.w * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit;
            return true;
        }

        public static IEnumerable<string> RequiredPaths()
        {
            foreach (var weapon in WeaponCatalog.All)
            {
                yield return WeaponPath(weapon.Type);
                for (var f = 0; f < AttackFrameCounts[CatalogIndex(weapon.Type)]; f++)
                    yield return WeaponPath(weapon.Type, f);
            }
            for (var kind = 0; kind < EnemyNames.Length; kind++)
                for (var f = 0; f < 6; f++) yield return EnemyPath(kind, f);
        }

        public static IEnumerator PreloadEnemiesAsync()
        {
            // Any enemy can appear first, so warm their opening frames before later frames.
            for (var frame = 0; frame < 6; frame++)
                for (var kind = 0; kind < EnemyNames.Length; kind++)
                {
                    var key = EnemyPath(kind, frame);
                    if (Cache.ContainsKey(key)) continue;
                    var request = Resources.LoadAsync<Sprite>("GunArmyArt/" + key);
                    yield return request;
                    if (request.asset is Sprite sprite) Cache[key] = sprite;
                }
        }
    }
}

