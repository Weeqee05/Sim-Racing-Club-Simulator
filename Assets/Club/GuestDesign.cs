using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Jacket="224651", Cuff="142933", Skin="B97654", Jeans="384457", Stitch="D7D5BD";

        internal Transform Customer(Vector3 position)
        {
            var person=Group(root,"Visitor",position);
            var body=Group(person,"Spine",Vector3.zero);
            Loft(body,"Club jacket",Jacket,.79f,
                S(-.068f,.315f,.235f),S(-.035f,.333f,.254f),
                S(.016f,.352f,.262f),S(.074f,.346f,.248f),S(.124f,.35f,.246f,.005f),
                S(.151f,.34f,.236f),S(.2f,.353f,.242f),S(.28f,.37f,.257f),
                S(.367f,.409f,.274f,.009f),S(.421f,.425f,.25f,.006f),
                S(.47f,.4f,.216f),S(.51f,.319f,.181f),S(.542f,.19f,.155f));
            Loft(body,"Waist rib",Cuff,.75f,S(-.063f,.33f,.249f),S(-.018f,.358f,.265f));
            Loft(body,"Collar",Cuff,.89f,S(.49f,.27f,.218f),S(.538f,.24f,.202f),S(.58f,.207f,.179f));
            Loft(body,"Neck",Skin,1,S(.515f,.149f,.145f),S(.636f,.137f,.159f,.012f));
            Cord(body,"Zip",Alloy,.004f,new(0,0,.132f),new(0,.15f,.122f),new(0,.36f,.15f),
                new(0,.42f,.139f),new(0,.52f,.107f),new(0,.58f,.092f));
            Cord(body,"Yoke seam",Trim,.006f,new(-.19f,.396f,-.08f),new(-.118f,.359f,-.113f),
                new(0,.343f,-.134f),new(.118f,.359f,-.113f),new(.19f,.396f,-.08f));
            for (int j=-1;j<=1;j++)
                Detail(body,"Jacket crest",j*.028f,.405f,-.129f,.018f,.055f,.006f,j==1?Trim:Stitch,0,0,-21);
            Batch(body,"Torso");
            var head=Group(body,"Gaze",new Vector3(0,.553f,.018f));
            Loft(head,"Face",Skin,.9f,
                S(.016f,.058f,.066f,.056f),S(.028f,.097f,.122f,.033f),S(.055f,.142f,.156f,.017f),
                S(.092f,.164f,.192f,.008f),S(.127f,.171f,.205f,.005f),S(.147f,.17f,.199f,.002f),
                S(.181f,.174f,.204f),S(.219f,.161f,.184f),S(.25f,.122f,.142f),S(.267f,.056f,.071f));
            Loft(head,"Profile",Skin,.89f,S(.084f,.017f,.018f,.103f),S(.092f,.036f,.03f,.11f),
                S(.101f,.025f,.032f,.112f),S(.147f,.016f,.012f,.098f));
            Loft(head,"Beard","432E26",.82f,S(.009f,.056f,.081f,.054f),S(.024f,.093f,.121f,.04f),
                S(.044f,.134f,.138f,.03f),S(.061f,.149f,.144f,.023f));
            Detail(head,"Mouth",0,.068f,.104f,.052f,.006f,.007f,"713C31",.003f);
            Loft(head,"Hair","2E2524",.95f,S(.068f,.105f,.086f,-.068f),S(.119f,.169f,.132f,-.051f),
                S(.199f,.183f,.187f,-.019f),S(.254f,.132f,.139f,-.008f));
            Loft(head,"Panel cap",Cuff,.91f,S(.169f,.193f,.229f),S(.181f,.203f,.239f),
                S(.219f,.199f,.23f),S(.25f,.177f,.203f),S(.275f,.115f,.147f),S(.286f,.035f,.051f));
            Loft(head,"Peak",Cuff,.73f,S(.17f,.157f,.053f,.151f),S(.175f,.186f,.12f,.125f),
                S(.183f,.177f,.122f,.104f),S(.188f,.166f,.089f,.102f));
            for (int i=-1;i<=1;i++)
                Detail(head,"Cap logo",i*.016f,.212f,.116f,.011f,.033f,.005f,i==1?Trim:Stitch,0,0,22);
            for (int i=-1;i<=1;i+=2)
            {
                var eye=Group(head,"Eye",new Vector3(i*.034f,.126f,.101f));
                eye.localRotation=Quaternion.Euler(0,i*21,i*4);
                Loft(eye,"Sclera","DBC5AA",1,S(-.007f,.012f,.006f),S(-.002f,.031f,.01f),
                    S(.002f,.033f,.011f),S(.007f,.019f,.008f));
                Round(eye,"Iris",0,0,.005f,.014f,.003f,"271E1F");
                Round(eye,"Reflection",-.002f,.002f,.007f,.003f,.001f,Stitch);
                Detail(eye,"Lid",0,.006f,.004f,.031f,.004f,.005f,"3D2A24",.002f);
                Detail(head,"Brow",i*.036f,.145f,.1f,.044f,.008f,.008f,"3D2A24",.003f,0,7*i,i*18);
                Round(head,"Headphone pad",i*.095f,.119f,-.009f,.11f,.039f,Rubber,0,90);
                Round(head,"Cup",i*.12f,.119f,-.009f,.101f,.025f,Frame,0,90);
                Round(head,"Accent ring",i*.134f,.119f,-.009f,.083f,.006f,Trim,0,90);
                Round(head,"Inset",i*.137f,.119f,-.009f,.071f,.008f,Rubber,0,90);
            }
            var arc=new Vector3[21];
            for (int i=0;i<arc.Length;i++)
            {
                float angle=i*Mathf.PI/(arc.Length-1);
                arc[i]=new Vector3(.121f*Mathf.Cos(angle),.125f+.176f*Mathf.Sin(angle),-.013f);
            }
            Cord(head,"Headband",Rubber,.014f,arc);
            Batch(head,"Head");
            var driver=person.gameObject.AddComponent<DriverPose>();
            driver.spine=body;
            driver.head=head;
            for (int i=0;i<2;i++) driver.limbs[i]=MakeLimbs(person,i==0?-1:1);
            driver.Stride(0);
            return person;
        }

        DriverPose.Side MakeLimbs(Transform parent,int side)
        {
            var leg=Loft(parent,"Denim thigh",Jeans,.86f,S(-.034f,.104f,.122f),S(.006f,.128f,.145f),
                S(.042f,.135f,.16f),S(.087f,.142f,.146f),S(.17f,.145f,.166f),S(.32f,.173f,.202f),
                S(.401f,.181f,.213f),S(.463f,.172f,.184f),S(.51f,.115f,.121f));
            var shin=Loft(parent,"Trouser leg",Jeans,.89f,S(0,.111f,.105f),S(.05f,.117f,.108f),
                S(.07f,.13f,.121f),S(.092f,.108f,.111f),S(.141f,.118f,.118f),
                S(.285f,.132f,.148f,-.012f),S(.353f,.141f,.144f),S(.416f,.128f,.143f),S(.46f,.108f,.113f));
            var shoe=Group(parent,"Trainer",Vector3.zero);
            Loft(shoe,"Sole",Stitch,.67f,S(-.083f,.107f,.27f,.063f),S(-.06f,.115f,.284f,.066f),
                S(-.047f,.113f,.28f,.064f));
            Loft(shoe,"Upper",Rubber,.75f,S(-.052f,.115f,.282f,.063f),S(-.029f,.12f,.266f,.061f),
                S(-.007f,.104f,.228f,.043f),S(.021f,.107f,.164f,.011f),S(.055f,.108f,.127f,-.006f));
            for(int k=0;k<4;k++)
                Detail(shoe,"Lace",0,.039f-.01f*k,.052f+.02f*k,.066f,.007f,.011f,Stitch,.003f,21);
            Batch(shoe,"Trainer");
            var arm=Group(parent,"Upper arm",Vector3.zero);
            Loft(arm,"Team sleeve",Jacket,.92f,S(-.042f,.073f,.089f),S(.005f,.111f,.129f),
                S(.064f,.133f,.137f),S(.118f,.12f,.124f),S(.208f,.14f,.149f),
                S(.263f,.154f,.166f),S(.312f,.146f,.144f),S(.353f,.095f,.102f),S(.365f,.04f,.047f));
            Loft(arm,"Armband",Trim,.92f,S(.158f,.136f,.147f),S(.189f,.144f,.151f));
            Loft(arm,"Pin stripe",Stitch,.92f,S(.143f,.133f,.14f),S(.15f,.134f,.143f));
            Batch(arm,"Sleeve");
            var fore=Group(parent,"Lower arm",Vector3.zero);
            Loft(fore,"Sleeve folds",Jacket,.9f,S(.023f,.088f,.083f),S(.054f,.108f,.102f),
                S(.072f,.099f,.095f),S(.102f,.111f,.114f),S(.172f,.12f,.122f),S(.214f,.13f,.126f),
                S(.24f,.117f,.114f),S(.271f,.122f,.128f),S(.312f,.079f,.077f));
            Loft(fore,"Wrist rib",Cuff,.88f,S(-.021f,.082f,.076f),S(.041f,.092f,.091f));
            Batch(fore,"Forearm");
            var hand=Group(parent,"Glove",Vector3.zero);
            Detail(hand,"Palm",side*.019f,0,-.021f,.065f,.092f,.075f,Leather,.03f);
            for (int i=0;i<4;i++)
                Detail(hand,"Finger",0,.033f-i*.022f,.019f,.068f,.022f,.027f,Cuff,.01f);
            Detail(hand,"Thumb",-side*.026f,.021f,-.017f,.028f,.062f,.029f,Leather,.013f,38);
            Detail(hand,"Welt",side*.048f,.003f,-.024f,.009f,.057f,.016f,Trim,.004f,18);
            Batch(hand,"Glove "+side);
            return new DriverPose.Side {upper=arm,lower=fore,hand=hand,thigh=leg,shin=shin,shoe=shoe};
        }
    }
}
