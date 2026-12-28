using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        // The shell owns the original 20 cm solid wall. Its lining has a separate
        // transform so millimetre-scale trim never inherits the collider's scale.
        Transform eastWall=null, eastFinish, annex;

        internal void SetAnnex(bool expanded)
        {
            if(!eastWall || expanded==(annex && annex.gameObject.activeSelf)) return;
            float offset=expanded?4f:0f;
            eastWall.localPosition=new Vector3(4.1f+offset,1.5f,0);
            eastFinish.localPosition=Vector3.right*offset;
            if(!annex) BuildAnnex();
            annex.gameObject.SetActive(expanded);
            Physics.SyncTransforms();
        }

        void BuildAnnex()
        {
            annex=Group(root,"Annex",Vector3.zero);
            // Match the original slab exactly at x=4. No threshold or collider across the aisle.
            Box(annex,"Annex floor",6,-.1f,0,4,.2f,5,Rubber);
            Box(annex,"Annex ceiling",6,3.1f,0,4,.2f,5,Wall);
            Box(annex,"Annex back",6,1.5f,2.6f,4,3,.2f,Wall);
            Box(annex,"Annex front",6,1.5f,-2.6f,4,3,.2f,Wall);
            for(int x=0;x<4;x++)
            for(int z=-2;z<=2;z++)
                Detail(annex,"Porcelain tile",4.5f+x,-.004f,z,.995f,.01f,.995f,Tile);
            Detail(annex,"Acoustic floor",6,.003f,.25f,3.5f,.006f,3.5f,Felt);
            foreach(float z in new[]{-1.5f,2})
                Detail(annex,"Pit line",6,.007f,z,3.5f,.002f,.023f,Trim);
            foreach(float x in new[]{4.25f,7.75f})
                Detail(annex,"Pit line",x,.007f,.25f,.023f,.002f,3.5f,Trim);
            for(int i=0;i<12;i++)
                Detail(annex,"Marker",4.34f+.068f*i,.007f,-1.433f,.034f,.002f,.09f,Porcelain,0,0,0,28);

            // Continue the rear acoustic wall and its recessed power rails. The shallow
            // walnut fins frame the bay number, leaving the full equipment footprint clear.
            for(int i=0;i<8;i++)
                Detail(annex,"Sound panel",4.19f+i*.5f,1.48f,2.469f,.49f,2.83f,.058f,Cloth,.016f);
            foreach(float y in new[]{.153f,2.754f})
            {
                Detail(annex,"Wall rail",5.9675f,y,2.356f,4.005f,.078f,.093f,Frame,.009f);
                Detail(annex,"Cove",5.9675f,y-.041f,2.33f,4.005f,.013f,.033f,y>1?Warm:Accent);
            }
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<10;i++)
                Detail(annex,"Oak fin",6+side*(1.165f+i*.071f),1.5f,2.401f,.038f,2.98f,.075f,Oak,.005f);
            BayNumber();

            // Brick, low service trunking and a baffled cove face the rear sign.
            Detail(annex,"Brick return",6,1.5f,-2.49f,4,3,.024f,Brick);
            Detail(annex,"Kick rail",6,.066f,-2.455f,3.98f,.125f,.052f,Dark,.006f);
            Detail(annex,"Cable duct",5.96f,.356f,-2.443f,3.94f,.104f,.075f,Frame,.008f);
            Detail(annex,"Shadow gap",5.96f,2.725f,-2.411f,4.04f,.084f,.092f,Dark,.011f);
            Detail(annex,"Recess",5.96f,2.689f,-2.359f,4.04f,.011f,.008f,Warm);
            for(int i=0;i<3;i++)
            {
                float x=4.66f+i*1.34f;
                Detail(annex,"Service socket",x,.356f,-2.396f,.213f,.091f,.026f,Dark,.006f);
                foreach(int side in new[]{-1,1})
                {
                    Round(annex,"Outlet",x+side*.047f,.356f,-2.38f,.06f,.009f,Frame);
                    for(int j=-1;j<=1;j+=2)
                        Round(annex,"Pin",x+side*.047f+j*.0095f,.356f,-2.374f,.006f,.004f,Dark);
                }
            }

            foreach(float x in new[]{4.77f,6.36f,7.52f})
            {
                Detail(annex,"Suspended rail",x,2.91f,0,.121f,.106f,4.84f,Dark,.012f);
                Detail(annex,"Light blade",x,2.854f,0,.042f,.013f,4.45f,x==6.36f?Warm:Porcelain);
            }
            Batch(annex,"Annex finish");
            var contacts=new Contacts();
            contacts.Patch(6,.002f,.25f,3.49f,3.49f,.006f,.05f,.46f);
            PlaceContacts(annex,"Annex contacts",contacts);
            foreach(var surface in annex.GetComponentsInChildren<MeshRenderer>())
                surface.shadowCastingMode=ShadowCastingMode.Off;

            // Keep the shadow budget of the original hall. Illuminate faces from the
            // aisle and cross-light the equipment from the opposite rail.
            Spot("Bay key",new Vector3(4.77f,2.76f,-1.28f),new Vector3(6,.58f,.35f),"FFE0C5",11.7f,106,false,annex);
            Spot("Bay fill",new Vector3(6.36f,2.76f,1.49f),new Vector3(5.48f,.62f,-.51f),"D3E3FF",8.8f,104,false,annex);
            Spot("Bay wall wash",new Vector3(5.5f,2.69f,1.45f),new Vector3(5.93f,1.46f,2.42f),"FFDEB8",3.7f,123,false,annex);
        }

        // Original bent acrylic numerals on a shallow, offset backplate. Keep them
        // above the monitor tops so the second bay reads across an occupied room.
        void BayNumber()
        {
            Detail(annex,"Panel stand-off",6,1.99f,2.405f,1.72f,.944f,.079f,Frame,.015f);
            Detail(annex,"Number plate",6,1.99f,2.351f,1.78f,.983f,.033f,Dark,.014f);
            Detail(annex,"Registration stripe",5.25f,1.99f,2.33f,.071f,.982f,.014f,Trim);
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                Round(annex,"Panel fixings",6+i*.833f,1.99f+j*.43f,2.332f,.022f,.012f,Frame);
            Vector3 P(float x,float y)=>new(5.48f+x+.13f*y,1.68f+y,2.306f);
            Cord(annex,"Bay zero",Opal,.038f,
                P(.11f,0),P(.034f,.034f),P(0,.11f),P(0,.51f),P(.034f,.586f),P(.11f,.62f),
                P(.309f,.62f),P(.386f,.586f),P(.42f,.51f),P(.42f,.11f),P(.386f,.034f),P(.309f,0),P(.11f,0));
            Cord(annex,"Bay two",Opal,.038f,
                P(.639f,.489f),P(.65f,.56f),P(.689f,.604f),P(.757f,.62f),P(.965f,.62f),
                P(1.043f,.591f),P(1.078f,.525f),P(1.078f,.437f),P(1.037f,.37f),
                P(.695f,.176f),P(.651f,.117f),P(.641f,0),P(1.101f,0));
        }
    }
}
