using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // Shared visual-only animation for mounted weapons and UI artwork.
    public sealed class GunArmyWeaponEffect : MonoBehaviour
    {
        private SpriteRenderer weaponRenderer;
        private SpriteRenderer effectRenderer;
        private Image weaponImage;
        private Image effectImage;
        private WeaponType weaponType;
        private Sprite[] frames;
        private float[] durations;
        private int frame;
        private float remaining;
        private bool configured;
        private Vector2 sourceCenter;
        private bool uiAllowed;
        private Sprite measuredSprite;
        private float bladeAngle;
        // Normalized center, axis angle, and visible length / sprite width,
        // measured from opaque artwork. Rings use the lower body center and width.
        private static readonly System.Collections.Generic.Dictionary<string, Vector4> WeaponPoses =
            new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "0:attack_00", new Vector4(0.6053f, 0.4787f, 51.8106f, 0.5463f) },
            { "0:attack_01", new Vector4(0.6249f, 0.4692f, 46.7073f, 0.5458f) },
            { "0:attack_02", new Vector4(0.4730f, 0.4966f, 81.9545f, 0.5436f) },
            { "0:attack_03", new Vector4(0.4082f, 0.4816f, -83.1343f, 0.5449f) },
            { "0:attack_04", new Vector4(0.4296f, 0.4900f, -88.0792f, 0.5488f) },
            { "0:idle", new Vector4(0.5248f, 0.5477f, 30.5737f, 0.7834f) },
            { "2:attack_00", new Vector4(0.6239f, 0.4677f, 60.2423f, 0.5620f) },
            { "2:attack_01", new Vector4(0.6415f, 0.4552f, 55.1872f, 0.5612f) },
            { "2:attack_02", new Vector4(0.4957f, 0.4999f, -89.7343f, 0.5603f) },
            { "2:attack_03", new Vector4(0.4300f, 0.4845f, -74.8030f, 0.5618f) },
            { "2:attack_04", new Vector4(0.4517f, 0.4904f, -79.7517f, 0.5570f) },
            { "2:idle", new Vector4(0.5065f, 0.5758f, 40.8946f, 0.8267f) },
            { "5:attack_00", new Vector4(0.6650f, 0.4791f, 57.1919f, 0.5618f) },
            { "5:attack_01", new Vector4(0.6845f, 0.4635f, 52.1450f, 0.5591f) },
            { "5:attack_02", new Vector4(0.5248f, 0.5263f, 87.1681f, 0.5639f) },
            { "5:attack_03", new Vector4(0.4514f, 0.5243f, -78.0658f, 0.5577f) },
            { "5:attack_04", new Vector4(0.4758f, 0.5240f, -82.8380f, 0.5618f) },
            { "5:idle", new Vector4(0.4919f, 0.5768f, 42.0416f, 0.7809f) },
            { "6:idle", new Vector4(0.5309f, 0.5695f, 29.5003f, 0.7514f) },
            { "9:idle", new Vector4(0.5182f, 0.5560f, 38.9774f, 0.8408f) },
            { "10:idle", new Vector4(0.4867f, 0.5565f, 26.5022f, 0.7386f) },
            { "12:attack_00", new Vector4(0.6065f, 0.4587f, 55.2133f, 0.5705f) },
            { "12:attack_01", new Vector4(0.6249f, 0.4493f, 50.0417f, 0.5665f) },
            { "12:attack_02", new Vector4(0.4855f, 0.4801f, 85.4687f, 0.5711f) },
            { "12:attack_03", new Vector4(0.4240f, 0.4678f, -79.7350f, 0.5714f) },
            { "12:attack_04", new Vector4(0.4437f, 0.4745f, -84.7807f, 0.5705f) },
            { "12:idle", new Vector4(0.5329f, 0.5813f, 32.8946f, 0.8075f) },
            { "13:attack_00", new Vector4(0.6045f, 0.4738f, 62.7164f, 0.5660f) },
            { "13:attack_01", new Vector4(0.6235f, 0.4638f, 57.5905f, 0.5689f) },
            { "13:attack_02", new Vector4(0.4758f, 0.4921f, -87.3019f, 0.5659f) },
            { "13:attack_03", new Vector4(0.4112f, 0.4762f, -72.2327f, 0.5672f) },
            { "13:attack_04", new Vector4(0.4317f, 0.4842f, -77.3247f, 0.5681f) },
            { "13:idle", new Vector4(0.5254f, 0.5577f, 39.2369f, 0.7872f) },
            { "14:attack_00", new Vector4(0.6190f, 0.4566f, 60.4427f, 0.5718f) },
            { "14:attack_01", new Vector4(0.6374f, 0.4463f, 55.3349f, 0.5681f) },
            { "14:attack_02", new Vector4(0.4959f, 0.4870f, -89.6893f, 0.5690f) },
            { "14:attack_03", new Vector4(0.4338f, 0.4768f, -74.5521f, 0.5721f) },
            { "14:attack_04", new Vector4(0.4537f, 0.4807f, -79.6967f, 0.5676f) },
            { "14:idle", new Vector4(0.5181f, 0.5920f, 39.9757f, 0.8207f) },
            { "18:attack_00", new Vector4(0.6063f, 0.4448f, 59.0442f, 0.5834f) },
            { "18:attack_01", new Vector4(0.6190f, 0.4341f, 53.7523f, 0.5823f) },
            { "18:attack_02", new Vector4(0.5050f, 0.4693f, 88.6607f, 0.5782f) },
            { "18:attack_03", new Vector4(0.4554f, 0.4622f, -76.1001f, 0.5804f) },
            { "18:attack_04", new Vector4(0.4722f, 0.4629f, -81.0918f, 0.5871f) },
            { "18:idle", new Vector4(0.5063f, 0.5902f, 34.7244f, 0.7517f) },
            { "1:attack_00", new Vector4(0.50266f, 0.36755f, 0.00000f, 0.23404f) },
            { "1:attack_01", new Vector4(0.50489f, 0.37979f, 0.00000f, 0.22957f) },
            { "1:attack_02", new Vector4(0.50266f, 0.41543f, 0.00000f, 0.23404f) },
            { "1:idle", new Vector4(0.51053f, 0.41810f, 0.00000f, 0.56842f) },
            { "3:idle", new Vector4(0.50000f, 0.43107f, 0.00000f, 0.68750f) },
            { "4:idle", new Vector4(0.51786f, 0.46026f, 0.00000f, 0.74107f) },
            { "7:attack_00", new Vector4(0.51282f, 0.30833f, 0.00000f, 0.30128f) },
            { "7:attack_01", new Vector4(0.51282f, 0.32115f, 0.00000f, 0.30128f) },
            { "7:attack_02", new Vector4(0.51282f, 0.35321f, 0.00000f, 0.30128f) },
            { "7:idle", new Vector4(0.52020f, 0.41132f, 0.00000f, 0.58586f) },
            { "8:attack_00", new Vector4(0.50000f, 0.29161f, 0.00000f, 0.36129f) },
            { "8:attack_01", new Vector4(0.50000f, 0.30452f, 0.00000f, 0.36129f) },
            { "8:attack_02", new Vector4(0.50000f, 0.33677f, 0.00000f, 0.36129f) },
            { "8:idle", new Vector4(0.50000f, 0.39057f, 0.00000f, 0.70707f) },
            { "11:attack_00", new Vector4(0.51015f, 0.40508f, 0.00000f, 0.29442f) },
            { "11:attack_01", new Vector4(0.50383f, 0.40508f, 0.00000f, 0.29690f) },
            { "11:attack_02", new Vector4(0.51523f, 0.40960f, 0.00000f, 0.29442f) },
            { "11:attack_03", new Vector4(0.50508f, 0.40508f, 0.00000f, 0.29442f) },
            { "11:attack_04", new Vector4(0.51015f, 0.40508f, 0.00000f, 0.29442f) },
            { "11:idle", new Vector4(0.51786f, 0.41915f, 0.00000f, 0.65179f) },
            { "15:attack_00", new Vector4(0.50000f, 0.30263f, 0.00000f, 0.26974f) },
            { "15:attack_01", new Vector4(0.50000f, 0.31579f, 0.00000f, 0.26974f) },
            { "15:attack_02", new Vector4(0.50000f, 0.34868f, 0.00000f, 0.26974f) },
            { "15:idle", new Vector4(0.50667f, 0.40865f, 0.00000f, 0.68000f) },
            { "16:attack_00", new Vector4(0.49645f, 0.27872f, 0.00000f, 0.26241f) },
            { "16:attack_01", new Vector4(0.49291f, 0.28060f, 0.00000f, 0.26950f) },
            { "16:attack_02", new Vector4(0.50355f, 0.28085f, 0.00000f, 0.26241f) },
            { "16:attack_03", new Vector4(0.49291f, 0.27376f, 0.00000f, 0.26950f) },
            { "16:attack_04", new Vector4(0.50000f, 0.27872f, 0.00000f, 0.26950f) },
            { "16:idle", new Vector4(0.49342f, 0.40865f, 0.00000f, 0.60526f) },
            { "17:attack_00", new Vector4(0.50385f, 0.29828f, 0.00000f, 0.40000f) },
            { "17:attack_01", new Vector4(0.50385f, 0.31250f, 0.00000f, 0.40000f) },
            { "17:attack_02", new Vector4(0.50385f, 0.34412f, 0.00000f, 0.40000f) },
            { "17:idle", new Vector4(0.51010f, 0.44340f, 0.00000f, 0.64646f) },
            { "19:attack_00", new Vector4(0.50769f, 0.28000f, 0.00000f, 0.34615f) },
            { "19:attack_01", new Vector4(0.50385f, 0.28000f, 0.00000f, 0.35385f) },
            { "19:attack_02", new Vector4(0.51154f, 0.28000f, 0.00000f, 0.35385f) },
            { "19:attack_03", new Vector4(0.50385f, 0.27974f, 0.00000f, 0.35385f) },
            { "19:attack_04", new Vector4(0.51154f, 0.28000f, 0.00000f, 0.35385f) },
            { "19:idle", new Vector4(0.51765f, 0.41524f, 0.00000f, 0.67059f) },
            { "20:attack_00", new Vector4(0.50000f, 0.28000f, 0.00000f, 0.42308f) },
            { "20:attack_01", new Vector4(0.49315f, 0.28000f, 0.00000f, 0.42138f) },
            { "20:attack_02", new Vector4(0.50769f, 0.28519f, 0.00000f, 0.42308f) },
            { "20:attack_03", new Vector4(0.50000f, 0.28000f, 0.00000f, 0.42308f) },
            { "20:attack_04", new Vector4(0.50481f, 0.28000f, 0.00000f, 0.42885f) },
            { "20:idle", new Vector4(0.50505f, 0.42736f, 0.00000f, 0.69697f) },
            { "21:attack_00", new Vector4(0.50000f, 0.45103f, 0.00000f, 0.42759f) },
            { "21:attack_01", new Vector4(0.49655f, 0.45103f, 0.00000f, 0.43297f) },
            { "21:attack_02", new Vector4(0.50690f, 0.45103f, 0.00000f, 0.42759f) },
            { "21:attack_03", new Vector4(0.50000f, 0.44897f, 0.00000f, 0.42759f) },
            { "21:attack_04", new Vector4(0.50690f, 0.45103f, 0.00000f, 0.42759f) },
            { "21:idle", new Vector4(0.50446f, 0.48889f, 0.00000f, 0.69643f) },
            { "22:attack_00", new Vector4(0.50000f, 0.30789f, 0.00000f, 0.34868f) },
            { "22:attack_01", new Vector4(0.50000f, 0.32105f, 0.00000f, 0.34868f) },
            { "22:attack_02", new Vector4(0.50000f, 0.35395f, 0.00000f, 0.34868f) },
            { "22:idle", new Vector4(0.50000f, 0.42075f, 0.00000f, 0.68041f) },
            { "23:attack_00", new Vector4(0.50385f, 0.26842f, 0.00000f, 0.23077f) },
            { "23:attack_01", new Vector4(0.50000f, 0.26842f, 0.00000f, 0.23846f) },
            { "23:attack_02", new Vector4(0.51154f, 0.26871f, 0.00000f, 0.23077f) },
            { "23:attack_03", new Vector4(0.50385f, 0.26316f, 0.00000f, 0.23077f) },
            { "23:attack_04", new Vector4(0.50769f, 0.26842f, 0.00000f, 0.23846f) },
            { "23:idle", new Vector4(0.51392f, 0.40680f, 0.00000f, 0.64450f) },
            { "24:attack_00", new Vector4(0.50155f, 0.29609f, 0.00000f, 0.27392f) },
            { "24:attack_01", new Vector4(0.49662f, 0.29581f, 0.00000f, 0.27027f) },
            { "24:attack_02", new Vector4(0.50676f, 0.29865f, 0.00000f, 0.27703f) },
            { "24:attack_03", new Vector4(0.49662f, 0.29189f, 0.00000f, 0.27027f) },
            { "24:attack_04", new Vector4(0.50338f, 0.29392f, 0.00000f, 0.27027f) },
            { "24:idle", new Vector4(0.50595f, 0.41619f, 0.00000f, 0.59524f) },
            { "25:attack_00", new Vector4(0.50345f, 0.37034f, 0.00000f, 0.42069f) },
            { "25:attack_01", new Vector4(0.49655f, 0.37034f, 0.00000f, 0.42069f) },
            { "25:attack_02", new Vector4(0.50690f, 0.37517f, 0.00000f, 0.42759f) },
            { "25:attack_03", new Vector4(0.49807f, 0.37034f, 0.00000f, 0.42372f) },
            { "25:attack_04", new Vector4(0.50345f, 0.37034f, 0.00000f, 0.42069f) },
            { "25:idle", new Vector4(0.49550f, 0.45529f, 0.00000f, 0.69369f) },
            { "26:attack_00", new Vector4(0.50345f, 0.37448f, 0.00000f, 0.44828f) },
            { "26:attack_01", new Vector4(0.49655f, 0.37490f, 0.00000f, 0.44828f) },
            { "26:attack_02", new Vector4(0.51034f, 0.37931f, 0.00000f, 0.44828f) },
            { "26:attack_03", new Vector4(0.50000f, 0.37241f, 0.00000f, 0.44138f) },
            { "26:attack_04", new Vector4(0.50690f, 0.37579f, 0.00000f, 0.44138f) },
            { "26:idle", new Vector4(0.50446f, 0.46235f, 0.00000f, 0.71429f) },
            { "27:attack_00", new Vector4(0.50000f, 0.27626f, 0.00000f, 0.43165f) },
            { "27:attack_01", new Vector4(0.49640f, 0.27626f, 0.00000f, 0.43885f) },
            { "27:attack_02", new Vector4(0.50719f, 0.27757f, 0.00000f, 0.43165f) },
            { "27:attack_03", new Vector4(0.50000f, 0.27626f, 0.00000f, 0.43165f) },
            { "27:attack_04", new Vector4(0.50399f, 0.27626f, 0.00000f, 0.43806f) },
            { "27:idle", new Vector4(0.50463f, 0.43178f, 0.00000f, 0.70370f) },
            { "28:attack_00", new Vector4(0.50357f, 0.27786f, 0.00000f, 0.42857f) },
            { "28:attack_01", new Vector4(0.49643f, 0.27786f, 0.00000f, 0.42857f) },
            { "28:attack_02", new Vector4(0.50714f, 0.27786f, 0.00000f, 0.43571f) },
            { "28:attack_03", new Vector4(0.50000f, 0.27286f, 0.00000f, 0.43571f) },
            { "28:attack_04", new Vector4(0.50714f, 0.27286f, 0.00000f, 0.43571f) },
            { "28:idle", new Vector4(0.50459f, 0.42430f, 0.00000f, 0.70642f) },
            { "29:attack_00", new Vector4(0.50345f, 0.29154f, 0.00000f, 0.43448f) },
            { "29:attack_01", new Vector4(0.49655f, 0.28980f, 0.00000f, 0.43448f) },
            { "29:attack_02", new Vector4(0.51034f, 0.29448f, 0.00000f, 0.43448f) },
            { "29:attack_03", new Vector4(0.50000f, 0.28759f, 0.00000f, 0.42759f) },
            { "29:attack_04", new Vector4(0.50690f, 0.29009f, 0.00000f, 0.42759f) },
            { "29:idle", new Vector4(0.50446f, 0.41810f, 0.00000f, 0.69643f) },
            { "30:attack_00", new Vector4(0.50000f, 0.28088f, 0.00000f, 0.40769f) },
            { "30:attack_01", new Vector4(0.50000f, 0.29559f, 0.00000f, 0.40769f) },
            { "30:attack_02", new Vector4(0.50000f, 0.32500f, 0.00000f, 0.40769f) },
            { "30:idle", new Vector4(0.50000f, 0.41887f, 0.00000f, 0.66667f) },
            { "31:attack_00", new Vector4(0.50000f, 0.31724f, 0.00000f, 0.41379f) },
            { "31:attack_01", new Vector4(0.49310f, 0.31724f, 0.00000f, 0.41379f) },
            { "31:attack_02", new Vector4(0.50690f, 0.32207f, 0.00000f, 0.41379f) },
            { "31:attack_03", new Vector4(0.49762f, 0.31724f, 0.00000f, 0.41855f) },
            { "31:attack_04", new Vector4(0.50000f, 0.31724f, 0.00000f, 0.41379f) },
            { "31:idle", new Vector4(0.50000f, 0.43333f, 0.00000f, 0.66964f) },
            { "32:attack_00", new Vector4(0.50345f, 0.36000f, 0.00000f, 0.44828f) },
            { "32:attack_01", new Vector4(0.49655f, 0.36000f, 0.00000f, 0.44828f) },
            { "32:attack_02", new Vector4(0.51034f, 0.36266f, 0.00000f, 0.44828f) },
            { "32:attack_03", new Vector4(0.49655f, 0.36000f, 0.00000f, 0.44828f) },
            { "32:attack_04", new Vector4(0.50345f, 0.36000f, 0.00000f, 0.44828f) },
            { "32:idle", new Vector4(0.50000f, 0.44598f, 0.00000f, 0.72321f) },
            { "33:attack_00", new Vector4(0.50379f, 0.26350f, 0.00000f, 0.43939f) },
            { "33:attack_01", new Vector4(0.50379f, 0.27810f, 0.00000f, 0.43939f) },
            { "33:attack_02", new Vector4(0.50379f, 0.30791f, 0.00000f, 0.43939f) },
            { "33:idle", new Vector4(0.50495f, 0.39813f, 0.00000f, 0.72277f) },
            { "34:attack_00", new Vector4(0.50357f, 0.26714f, 0.00000f, 0.42857f) },
            { "34:attack_01", new Vector4(0.50357f, 0.28104f, 0.00000f, 0.42857f) },
            { "34:attack_02", new Vector4(0.50357f, 0.31500f, 0.00000f, 0.42857f) },
            { "34:idle", new Vector4(0.50463f, 0.41682f, 0.00000f, 0.70370f) },
            { "35:attack_00", new Vector4(0.50000f, 0.26642f, 0.00000f, 0.42105f) },
            { "35:attack_01", new Vector4(0.50000f, 0.28102f, 0.00000f, 0.42105f) },
            { "35:attack_02", new Vector4(0.50000f, 0.31241f, 0.00000f, 0.42105f) },
            { "35:idle", new Vector4(0.50490f, 0.41121f, 0.00000f, 0.68627f) },
            { "36:attack_00", new Vector4(0.50345f, 0.39724f, 0.00000f, 0.46207f) },
            { "36:attack_01", new Vector4(0.50345f, 0.41103f, 0.00000f, 0.46207f) },
            { "36:attack_02", new Vector4(0.50345f, 0.44552f, 0.00000f, 0.46207f) },
            { "36:idle", new Vector4(0.50446f, 0.47215f, 0.00000f, 0.75000f) },
            { "37:attack_00", new Vector4(0.50385f, 0.26444f, 0.00000f, 0.38462f) },
            { "37:attack_01", new Vector4(0.49615f, 0.26444f, 0.00000f, 0.38462f) },
            { "37:attack_02", new Vector4(0.50769f, 0.26444f, 0.00000f, 0.37692f) },
            { "37:attack_03", new Vector4(0.50000f, 0.25926f, 0.00000f, 0.37692f) },
            { "37:attack_04", new Vector4(0.50385f, 0.26444f, 0.00000f, 0.38462f) },
            { "37:idle", new Vector4(0.50000f, 0.39434f, 0.00000f, 0.65263f) },
            { "38:attack_00", new Vector4(0.50000f, 0.23731f, 0.00000f, 0.24427f) },
            { "38:attack_01", new Vector4(0.49618f, 0.23731f, 0.00000f, 0.25191f) },
            { "38:attack_02", new Vector4(0.50763f, 0.23731f, 0.00000f, 0.24427f) },
            { "38:attack_03", new Vector4(0.50000f, 0.23346f, 0.00000f, 0.24427f) },
            { "38:attack_04", new Vector4(0.50382f, 0.23731f, 0.00000f, 0.25191f) },
            { "38:idle", new Vector4(0.50486f, 0.35243f, 0.00000f, 0.58942f) },
            { "39:attack_00", new Vector4(0.50345f, 0.35503f, 0.00000f, 0.40690f) },
            { "39:attack_01", new Vector4(0.50345f, 0.36853f, 0.00000f, 0.40690f) },
            { "39:attack_02", new Vector4(0.50345f, 0.40272f, 0.00000f, 0.40690f) },
            { "39:idle", new Vector4(0.50446f, 0.48673f, 0.00000f, 0.66071f) },
        };

        private float effectSide;

        private void MeasurePose(Sprite sprite)
        {
            if (sprite == measuredSprite) return;
            measuredSprite = sprite;
            bladeAngle = 0f;
            if (sprite == null) return;
            if (WeaponPoses.TryGetValue(GunArmyArtifactArt.CatalogIndex(weaponType) + ":" + sprite.name, out var pose))
            {
                sourceCenter = (Vector2.Scale(sprite.rect.size, new Vector2(pose.x, pose.y)) - sprite.pivot) / sprite.pixelsPerUnit;
                var shape = GunArmyWeaponEffectData.Shape(weaponType);
                var footprint = GunArmyWeaponEffectData.Footprint(weaponType);
                bladeAngle = pose.z - footprint.z;
                var span = pose.w * sprite.rect.width / sprite.pixelsPerUnit;
                effectSide = span * (shape == GunArmyWeaponEffectShape.Ring ? 1.06f : .90f) / footprint.w;
                var opticalOffset = new Vector3(footprint.x, footprint.y, 0f) * effectSide;
                sourceCenter -= (Vector2)(Quaternion.Euler(0f, 0f, bladeAngle) * opticalOffset);
                return;
            }
            if (GunArmyArt.TryGetWeaponVisibleBounds(weaponType, sprite, out var min, out var max))
            {
                sourceCenter = (min + max) * .5f;
                effectSide = Mathf.Max(max.x - min.x, max.y - min.y);
            }
            else
            {
                sourceCenter = sprite.bounds.center;
                effectSide = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            }
        }

        public static void AttachWorld(SpriteRenderer weapon, WeaponType type)
        {
            var view = weapon.GetComponent<GunArmyWeaponEffect>();
            if (view == null) view = weapon.gameObject.AddComponent<GunArmyWeaponEffect>();
            view.weaponRenderer = weapon;
            if (view.effectRenderer == null)
            {
                var child = new GameObject("Weapon Star Effect");
                child.transform.SetParent(weapon.transform, false);
                view.effectRenderer = child.AddComponent<SpriteRenderer>();
            }
            view.Configure(type);
            view.UpdateWorldLayout();
        }

        public static void AttachUI(Image weapon, WeaponType type)
        {
            var allowed = weapon.sprite == GunArmyArt.GetWeaponReference(type) &&
                weapon.color.r > 0.1f && weapon.color.g > 0.1f && weapon.color.b > 0.1f;
            var view = weapon.GetComponent<GunArmyWeaponEffect>();
            if (view == null && !allowed) return;
            if (view == null) view = weapon.gameObject.AddComponent<GunArmyWeaponEffect>();
            view.weaponImage = weapon;
            view.uiAllowed = allowed;
            if (view.effectImage == null)
            {
                var child = new GameObject("Weapon Star Effect", typeof(RectTransform));
                child.transform.SetParent(weapon.transform, false);
                view.effectImage = child.AddComponent<Image>();
                view.effectImage.raycastTarget = false;
                view.effectImage.preserveAspect = true;
                child.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            view.Configure(type);
            view.UpdateUiLayout();
        }

        private void Configure(WeaponType type)
        {
            if (!configured || weaponType != type)
            {
                weaponType = type;
                frames = GunArmyWeaponEffectData.Frames(type);
                durations = GunArmyWeaponEffectData.FrameDurations(type);
                frame = 0;
                remaining = durations[0];
                configured = true;
            }
            var tint = GunArmyWeaponEffectData.StarColor(type);
            if (effectRenderer != null) effectRenderer.color = tint;
            if (effectImage != null) effectImage.color = tint;
            measuredSprite = null;
            ShowFrame();
        }

        private void LateUpdate()
        {
            if (!configured) return;
            if (weaponImage != null)
            {
                UpdateUiLayout();
                if (!effectImage.enabled) return;
            }
            else
            {
                UpdateWorldLayout();
                if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused || !effectRenderer.enabled) return;
            }
            remaining -= weaponImage != null ? Time.unscaledDeltaTime : Time.deltaTime;
            while (remaining <= 0f)
            {
                frame = (frame + 1) % frames.Length;
                remaining += durations[frame];
            }
            ShowFrame();
        }

        private void ShowFrame()
        {
            if (effectRenderer != null) effectRenderer.sprite = frames[frame];
            if (effectImage != null) effectImage.sprite = frames[frame];
        }

        private void UpdateWorldLayout()
        {
            if (weaponRenderer == null || effectRenderer == null || frames[frame] == null) return;
            effectRenderer.enabled = weaponRenderer.enabled && weaponRenderer.sprite != null;
            effectRenderer.sortingLayerID = weaponRenderer.sortingLayerID;
            effectRenderer.sortingOrder = weaponRenderer.sortingOrder + 1;
            effectRenderer.flipX = weaponRenderer.flipX;
            effectRenderer.flipY = weaponRenderer.flipY;
            MeasurePose(weaponRenderer.sprite);
            var center = sourceCenter;
            if (weaponRenderer.flipX) center.x = -center.x;
            if (weaponRenderer.flipY) center.y = -center.y;
            var effectTransform = effectRenderer.transform;
            effectTransform.localPosition = center;
            effectTransform.localRotation = Quaternion.Euler(0f, 0f,
                weaponRenderer.flipX != weaponRenderer.flipY ? -bladeAngle : bladeAngle);
            var side = Mathf.Max(0.001f, frames[frame].bounds.size.x);
            effectTransform.localScale = Vector3.one * (effectSide / side);
        }

        private void UpdateUiLayout()
        {
            if (weaponImage == null || effectImage == null) return;
            effectImage.enabled = uiAllowed && weaponImage.enabled && weaponImage.sprite != null &&
                weaponImage.color.a > 0f && frames[frame] != null;
            if (!effectImage.enabled) return;
            var sprite = weaponImage.sprite;
            MeasurePose(sprite);
            var area = weaponImage.rectTransform.rect.size;
            var fit = Mathf.Min(area.x / sprite.rect.width, area.y / sprite.rect.height);
            var rect = effectImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.Euler(0f, 0f, bladeAngle);
            rect.anchoredPosition = (sourceCenter * sprite.pixelsPerUnit + sprite.pivot - sprite.rect.size * 0.5f) * fit;
            rect.sizeDelta = Vector2.one * (effectSide * sprite.pixelsPerUnit * fit);
        }
    }
}
