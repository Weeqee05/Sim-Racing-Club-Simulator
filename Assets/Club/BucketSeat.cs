using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Shell="1D232B", Webbing="C64525", Suede="424149", SeatWeave="596575";

        void Bucket(Transform t)
        {
            // A single flared bucket with swept-up side walls, bolsters and a recessed foam insert.
            Loft(t,"Carbon monocoque",Shell,.67f,
                S(.27f,.4f,.445f,-.47f),S(.295f,.494f,.55f,-.467f),
                S(.338f,.544f,.614f,-.448f,.038f),S(.399f,.573f,.562f,-.457f,.051f),
                S(.472f,.582f,.36f,-.536f,.195f),S(.527f,.572f,.181f,-.618f,.212f),
                S(.596f,.55f,.131f,-.639f,.166f),S(.714f,.514f,.112f,-.665f,.127f),
                S(.831f,.512f,.111f,-.691f,.137f),S(.947f,.62f,.11f,-.728f,.201f),
                S(.997f,.645f,.11f,-.741f,.192f),S(1.049f,.608f,.108f,-.752f,.158f),
                S(1.118f,.435f,.118f,-.765f,.063f),S(1.169f,.373f,.13f,-.782f,.039f),
                S(1.264f,.346f,.132f,-.8f,.038f),S(1.318f,.284f,.117f,-.812f,.025f),
                S(1.336f,.151f,.091f,-.813f,.011f));
            Loft(t,"Contoured cushion",Suede,.63f,S(.352f,.375f,.451f,-.402f),
                S(.383f,.443f,.519f,-.397f),S(.424f,.446f,.504f,-.394f),
                S(.443f,.407f,.432f,-.384f),S(.449f,.33f,.29f,-.377f));
            for (int j=0;j<5;j++)
                Detail(t,"Seat pleat",0,.448f,-.493f+j*.067f,.345f,.031f,.066f,SeatWeave,.014f,3);
            Loft(t,"Lumbar pad",SeatWeave,.69f,S(.423f,.364f,.121f,-.548f),S(.526f,.422f,.182f,-.554f,.068f),
                S(.615f,.387f,.151f,-.568f,.057f),S(.771f,.35f,.147f,-.597f,.05f),
                S(.879f,.346f,.15f,-.629f,.045f),S(.946f,.323f,.147f,-.637f,.036f),
                S(1.014f,.269f,.118f,-.679f,.032f));
            // Raised centre panels follow the lumbar rake. Recessed breaks let the foam flex.
            for(int j=0;j<5;j++)
            {
                float y=.607f+.073f*j;
                Detail(t,"Lumbar pleat",0,y,-.491f-.185f*(y-.607f),
                    .21f-.009f*j,.072f,.034f,SeatWeave,.016f,-10);
            }
            Loft(t,"Neck roll",Suede,.78f,S(1.109f,.187f,.088f,-.721f),
                S(1.158f,.294f,.141f,-.726f,.052f),S(1.24f,.32f,.158f,-.734f,.041f),
                S(1.297f,.287f,.13f,-.75f,.034f),S(1.314f,.18f,.098f,-.765f));
            // Inlaid woven headrest, embroidered club mark, charcoal seam and return.
            Loft(t,"Headrest insert",SeatWeave,.7f,S(1.14f,.112f,.034f,-.664f),
                S(1.16f,.187f,.045f,-.664f),S(1.231f,.201f,.049f,-.671f),
                S(1.273f,.16f,.042f,-.693f),S(1.284f,.089f,.027f,-.702f));
            for(int stripe=-1;stripe<=1;stripe++)
                Detail(t,"Embroidery",.024f*stripe,1.207f,-.642f,.016f,.043f,.004f,
                    stripe==-1 ? Webbing : Stitch,.001f,-7,18);
            for (int i=-1;i<=1;i+=2)
            {
                Cord(t,"Neck seam "+i,Leather,.0026f,new(i*.037f,1.145f,-.648f),
                    new(i*.089f,1.166f,-.653f),new(i*.100f,1.226f,-.66f),
                    new(i*.078f,1.269f,-.684f),new(i*.042f,1.282f,-.693f));
                Loft(t,"Hip wing",Suede,.81f,S(.326f,.086f,.483f,-.423f),
                    S(.379f,.115f,.601f,-.408f),S(.437f,.112f,.59f,-.401f),
                    S(.485f,.098f,.539f,-.404f),S(.53f,.071f,.372f,-.423f),
                    S(.566f,.045f,.17f,-.519f)).localPosition=Vector3.right*i*.242f;
                var wing=Loft(t,"Rib wing",Suede,.85f,S(.486f,.084f,.178f,-.455f),
                    S(.555f,.093f,.193f,-.446f),S(.684f,.097f,.194f,-.513f),
                    S(.82f,.089f,.178f,-.548f),S(.914f,.12f,.223f,-.565f),
                    S(.972f,.151f,.25f,-.566f),S(1.018f,.143f,.208f,-.58f),
                    S(1.073f,.079f,.12f,-.635f));
                wing.localPosition=Vector3.right*i*.229f;
                Cord(t,"Piping "+i,Webbing,.0065f,new(i*.26f,.465f,-.13f),new(i*.278f,.503f,-.191f),
                    new(i*.282f,.535f,-.33f),new(i*.269f,.564f,-.419f),new(i*.27f,.687f,-.477f),
                    new(i*.269f,.801f,-.528f),new(i*.296f,.935f,-.509f),new(i*.304f,.989f,-.529f),
                    new(i*.288f,1.032f,-.591f),new(i*.215f,1.109f,-.699f),
                    new(i*.163f,1.148f,-.754f));
                Cord(t,"Bolster welt "+i,Leather,.004f,new(i*.295f,.388f,-.232f),
                    new(i*.299f,.422f,-.328f),new(i*.298f,.435f,-.431f),
                    new(i*.292f,.451f,-.551f),new(i*.282f,.467f,-.586f));
                Cord(t,"Shoulder seam "+i,Leather,.005f,new(i*.274f,.624f,-.479f),
                    new(i*.278f,.705f,-.517f),new(i*.273f,.827f,-.548f),
                    new(i*.289f,.916f,-.565f),new(i*.304f,.977f,-.569f),
                    new(i*.295f,1.023f,-.598f),new(i*.266f,1.075f,-.647f));
                Detail(t,"Bracket",i*.267f,.295f,-.461f,.024f,.173f,.397f,Frame,.01f);
                foreach(float z in new[]{-.573f,-.34f})
                    Round(t,"Seat bolt",i*.283f,.313f,z,.032f,.012f,Alloy,0,90);
                // Wrap the upper strap over the shoulder guide and down to its lap adjuster.
                Detail(t,"Front eyelet",i*.111f,1.051f,-.669f,.104f,.065f,.032f,Frame,.015f,-14);
                Detail(t,"Belt aperture",i*.111f,1.051f,-.65f,.087f,.043f,.014f,Rubber,.006f,-14);
                Detail(t,"Shoulder loop",i*.111f,1.009f,-.592f,.052f,.16f,.013f,Webbing,.006f,-44);
                Detail(t,"Webbing",i*.116f,.73f,-.49f,.052f,.49f,.014f,Webbing,.006f,-12);
                Detail(t,"Shoulder pad",i*.116f,.839f,-.5f,.07f,.168f,.023f,Leather,.01f,-12);
                Detail(t,"Strap trim",i*.116f,.837f,-.486f,.046f,.011f,.004f,Webbing,.001f,-12);
                Detail(t,"Adjuster",i*.116f,.626f,-.459f,.066f,.056f,.015f,Frame,.006f,-12);
                Detail(t,"Adjuster bar",i*.116f,.625f,-.45f,.052f,.011f,.006f,Alloy,.002f,-12);
                Detail(t,"Lap strap",i*.116f,.498f,-.397f,.052f,.135f,.014f,Webbing,.006f,-73);
                Detail(t,"Tongue",i*.116f,.48f,-.313f,.045f,.011f,.051f,Alloy,.005f);
                Detail(t,"Tongue slot",i*.116f,.486f,-.305f,.025f,.003f,.012f,Rubber,.001f);
                Detail(t,"Harness port",i*.111f,1.051f,-.797f,.106f,.065f,.047f,Frame,.019f,-14);
                Detail(t,"Harness insert",i*.111f,1.051f,-.82f,.084f,.042f,.022f,Rubber,.01f,-14);
                Detail(t,"Belt",i*.111f,.78f,-.765f,.051f,.546f,.016f,Webbing,.006f,-13);
                Detail(t,"Buckle",i*.111f,.887f,-.794f,.071f,.074f,.023f,Rubber,.009f,-13);
                Detail(t,"Latch",i*.111f,.886f,-.807f,.046f,.023f,.012f,Alloy,.005f,-13);
                Cord(t,"Shell relief "+i,Frame,.009f,new(i*.141f,.421f,-.688f),
                    new(i*.172f,.782f,-.68f),new(i*.238f,.987f,-.677f),new(i*.169f,1.092f,-.771f));
            }
            for (int i=-1;i<=1;i++)
                Detail(t,"Logo",i*.044f,1.236f,-.864f,.027f,.074f,.013f,i==1 ? Trim : Stitch,.004f,-11,-22);
        }

        void Wheel(Transform rig)
        {
            var w=Group(rig,"Steering",new Vector3(0,.912f,-.061f));
            Ring(w,0,0,0,.161f,Suede);
            Detail(w,"Index",0,.161f,0,.023f,.041f,.042f,Trim,.01f);
            Round(w,"Hub",0,0,-.008f,.126f,.036f,Shell);
            Round(w,"Lock ring",0,0,-.031f,.077f,.015f,Frame);
            Round(w,"Rotor",0,0,-.039f,.057f,.011f,Rubber);
            Round(w,"Selector",0,0,-.046f,.033f,.009f,Trim);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                Round(w,"Hex",.048f*Mathf.Sin(a),.048f*Mathf.Cos(a),-.029f,.009f,.009f,Alloy);
            }
            for (int i=-1;i<=1;i+=2)
            {
                Detail(w,"Thumb rest",i*.104f,.004f,0,.121f,.063f,.027f,Shell,.012f,0,i*9);
                Detail(w,"Spoke",i*.043f,-.091f,0,.031f,.141f,.017f,Frame,.007f,0,i*29);
                Detail(w,"Paddle",i*.11f,.028f,.049f,.045f,.126f,.013f,Alloy,.006f,0,-i*14);
                Detail(w,"Grip",i*.15f,.015f,0,.048f,.115f,.048f,Leather,.022f,0,i*7);
                for(int j=0;j<3;j++)
                    Round(w,"Switch",i*(.081f+j*.019f),.016f,-.017f,.015f,.011f,
                        j==1 ? Alloy : i==1 ? Accent : Ice);
                Round(w,"Encoder",i*.095f,-.013f,-.022f,.028f,.018f,Frame);
                Detail(w,"Pointer",i*.095f,-.007f,-.033f,.004f,.011f,.004f,Stitch);
            }
            Batch(w,"Wheel");
        }
    }
}
