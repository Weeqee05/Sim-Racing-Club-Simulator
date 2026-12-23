using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Brass="DAB479", Enamel="D9D6C7", Glaze="17263A";

        void Cup(Transform rack,float x,float scale)
        {
            var t=Group(rack,"Podium",new Vector3(x,0,0));
            t.localScale=Vector3.one*scale;
            Detail(t,"Base",0,.024f,0,.13f,.048f,.126f,Dark,.008f);
            Detail(t,"Plate",0,.025f,-.064f,.079f,.023f,.003f,Brass);
            Loft(t,"Trophy",Brass,1,S(.048f,.084f,.084f),S(.062f,.09f,.09f),
                S(.074f,.054f,.054f),S(.11f,.027f,.027f),S(.153f,.023f,.023f),
                S(.166f,.057f,.057f),S(.19f,.074f,.074f),S(.229f,.124f,.124f),
                S(.271f,.135f,.135f),S(.298f,.156f,.156f),S(.306f,.163f,.163f));
            Round(t,"Lip",0,.307f,0,.146f,.003f,"855730",0);
            for (int i=-1;i<=1;i+=2)
                Cord(t,"Trophy ear "+i,Brass,.007f,new(.063f*i,.276f,0),new(.094f*i,.285f,0),
                    new(.112f*i,.278f,0),new(.114f*i,.251f,0),new(.104f*i,.227f,0),
                    new(.077f*i,.202f,0),new(.034f*i,.19f,0));
            Batch(t,"Prize");
        }

        void Helmet(Transform rack,float x)
        {
            var t=Group(rack,"Endurance helmet",new Vector3(x,0,0));
            t.localRotation=Quaternion.Euler(0,32,0);
            Loft(t,"Fibreglass",Enamel,.89f,S(0,.217f,.244f),S(.028f,.251f,.296f,-.011f),
                S(.068f,.26f,.301f,-.013f),S(.092f,.258f,.308f,-.01f),S(.151f,.257f,.295f),
                S(.188f,.232f,.268f,.008f),S(.231f,.184f,.217f,.009f),S(.263f,.109f,.17f),
                S(.277f,.045f,.071f));
            Loft(t,"Livery",Trim,.89f,S(.037f,.257f,.308f,-.013f),S(.054f,.266f,.31f,-.013f));
            Loft(t,"Mirror visor",Glaze,.92f,S(.092f,.243f,.092f,-.105f),
                S(.111f,.266f,.145f,-.102f),S(.171f,.269f,.134f,-.081f),S(.181f,.24f,.114f,-.085f));
            for(int i=-1;i<=1;i+=2)
            {
                Round(t,"Pivot",i*.131f,.13f,-.061f,.04f,.011f,Frame,0,90);
                for(int j=0;j<3;j++)
                    Detail(t,"Vent",.046f*i,.067f+j*.009f,-.163f,.041f,.005f,.008f,Dark,.002f,0,i*4,-i*14);
                Cord(t,"Pinstripe "+i,Trim,.011f,new(.034f*i,.186f,-.125f),new(.034f*i,.23f,-.096f),
                    new(.034f*i,.264f,-.07f),new(.034f*i,.275f,0),new(.034f*i,.26f,.069f),
                    new(.034f*i,.212f,.127f));
            }
            Batch(t,"Helmet");
        }

        void Studio()
        {
            // The entry and the lounge share a continuous timber dado and a strip of cove light.
            Detail(root,"Lounge panel",1.795f,.566f,-2.476f,4.29f,1.13f,.041f,Oak);
            Detail(root,"Lounge trim",1.795f,1.124f,-2.442f,4.29f,.053f,.048f,Frame,.006f);
            Detail(root,"Lounge glow",1.795f,1.144f,-2.415f,4.29f,.008f,.012f,Warm);
            Detail(root,"Shadow gap",1.795f,2.725f,-2.411f,4.29f,.084f,.092f,Dark,.011f);
            Detail(root,"Recess",1.795f,2.689f,-2.359f,4.29f,.011f,.008f,Warm);
            for(int i=0;i<17;i++)
                Detail(root,"Joint",-.23f+i*.249f,.551f,-2.452f,.006f,1.09f,.009f,Dark);
            for(int i=0;i<9;i++)
                Detail(root,"Fins",3.328f+i*.071f,1.915f,-2.451f,.032f,1.505f,.087f,Oak,.005f);
            var prizes=Group(root,"Race archive",new Vector3(2.024f,1.407f,-2.345f));
            prizes.localRotation=Quaternion.Euler(0,180,0);
            Detail(prizes,"Recess",0,.32f,.135f,2.09f,.76f,.022f,Leather,.01f);
            foreach(float h in new[]{-.025f,.685f})
                Detail(prizes,"Walnut shelf",0,h,0,2.137f,.048f,.288f,Oak,.01f);
            for(int i=-1;i<=1;i+=2)
                Detail(prizes,"Side",i*1.047f,.334f,0,.043f,.685f,.28f,Oak,.008f);
            Detail(prizes,"Display light",0,.656f,-.119f,2.04f,.01f,.014f,Warm);
            Detail(prizes,"Edge",0,-.012f,-.145f,2.044f,.006f,.006f,Brass);
            Cup(prizes,-.559f,1.37f);
            Cup(prizes,-.863f,.86f);
            Cup(prizes,-.258f,1.07f);
            Helmet(prizes,.128f);
            for(int j=0;j<7;j++)
            {
                float x=.49f+j*.075f;
                float h=.224f+(j%3)*.031f;
                Detail(prizes,"Season book",x,h*.5f,0,.073f,h,.193f,j%3==0 ? Trim:j%3==1?Cloth:Enamel,.006f);
                Detail(prizes,"Band",x,.066f,-.098f,.061f,.021f,.006f,Brass);
            }
            Batch(prizes,"Cabinet");
            Spot("Showcase",new Vector3(2.34f,2.04f,-1.948f),new Vector3(2.321f,1.527f,-2.36f),"FFCE8E",1.75f,118,false);
            var shelf=Group(root,"Counter archive",new Vector3(-2.775f,1.896f,-.113f));
            Helmet(shelf,-.142f);
            Cup(shelf,.281f,.93f);
            for(int i=-1;i<=1;i+=2)
                Detail(root,"Shelf standard",-2.775f+.94f*i,2.285f,-.074f,.022f,.796f,.046f,Frame);
            Detail(root,"Shelf canopy",-2.775f,2.662f,-.128f,2.251f,.049f,.263f,Frame,.008f);
            Detail(root,"Shelf lamp",-2.775f,2.634f,-.207f,2.125f,.012f,.021f,Warm);
            Spot("Pit shelf",new Vector3(-2.75f,2.51f,-.491f),new Vector3(-2.73f,1.96f,-.105f),"FFC686",1.86f,111,false);

            // Paper logbook and pen next to the keyboard.
            Detail(root,"Logbook",-3.105f,.893f,-.76f,.186f,.022f,.239f,Leather,.009f,0,0,-9);
            Detail(root,"Paper",-3.105f,.905f,-.76f,.177f,.005f,.225f,Enamel,0,0,0,-9);
            for(int j=0;j<6;j++)
                Detail(root,"Ruling",-3.105f-j*.003f,.908f,-.78f+j*.018f,.122f,.001f,.002f,Frame,0,0,0,-9);
            Detail(root,"Pen",-3.059f,.914f,-.802f,.009f,.01f,.151f,Trim,.004f,0,0,11);
            // Small workshop beside the delivery area. Keep all details outside the aisle.
            for(int i=0;i<4;i++)
            {
                float z=.477f+i*.557f;
                Detail(root,"Locker",-3.821f,1.049f,z,.327f,2.094f,.542f,Frame,.014f);
                Detail(root,"Inset",-3.648f,1.037f,z,.027f,1.961f,.487f,Cloth,.013f);
                for(int j=0;j<5;j++)
                    Detail(root,"Louvre",-3.63f,1.771f+j*.033f,z,.012f,.014f,.291f,Dark);
                Detail(root,"Label",-3.63f,1.603f,z,.012f,.082f,.165f,Enamel);
                Detail(root,"Handle",-3.609f,1.129f,z+.142f,.048f,.19f,.032f,Alloy,.012f);
            }
            Box(root,"Locker collision",-3.802f,1.047f,1.311f,.37f,2.094f,2.216f,Frame)
                .GetComponent<MeshRenderer>().enabled=false;
            Detail(root,"Tool board",-2.645f,1.476f,2.462f,1.434f,1.29f,.045f,Cloth,.018f);
            Detail(root,"Header",-2.645f,2.107f,2.432f,1.411f,.035f,.027f,Trim);
            for(int j=0;j<6;j++)
            {
                float x=-3.168f+j*.143f;
                float h=.253f+j*.05f;
                Detail(root,"Ratchet",x,1.941f-h*.5f,2.386f,.029f,h,.039f,Alloy,.01f);
                Round(root,"Socket",x,1.941f,2.381f,.066f,.052f,Alloy);
                Round(root,"Socket centre",x,1.941f,2.353f,.035f,.01f,Dark);
                Detail(root,"Grip",x,1.929f-h,2.378f,.041f,.145f,.052f,Trim,.017f);
            }
            Ring(root,-2.218f,1.751f,2.368f,.185f,Rubber);
            Ring(root,-2.218f,1.748f,2.324f,.162f,Frame);
            Detail(root,"Tool shelf",-2.645f,1.112f,2.316f,1.423f,.043f,.261f,Oak,.009f);
            for(int i=0;i<3;i++)
                Detail(root,"Parts bin",-3.11f+i*.452f,1.221f,2.322f,.41f,.167f,.217f,Frame,.02f);
        }
    }
}
