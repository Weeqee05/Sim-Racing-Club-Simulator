using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Glazing="8BAFBE";

        void Shopfront()
        {
            var glass=Paint(Glazing);
            glass.SetOverrideTag("RenderType","Transparent");
            glass.SetFloat("_Surface",1);
            glass.SetFloat("_SrcBlend",(float)BlendMode.One);
            glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite",0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            // Keep reflected room geometry without hard pinpoints from the fill lights.
            glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            glass.SetFloat("_SpecularHighlights",0);
            glass.SetFloat("_Smoothness",.91f);
            var tint=glass.color;
            tint.a=.105f;
            glass.color=tint;
            glass.renderQueue=(int)RenderQueue.Transparent;
            foreach(string pass in new[]{"ShadowCaster","DepthOnly","DepthNormals"}) glass.SetShaderPassEnabled(pass,false);

            Detail(root,"Lintel",-1.56f,2.58f,-2.6f,4.88f,.84f,.2f,Wall);
            Detail(root,"Door pocket",.16f,1.08f,-2.6f,1.44f,2.16f,.2f,Wall);
            Detail(root,"Spandrel",-2.82f,.191f,-2.6f,2.36f,.382f,.2f,Counter);
            Detail(root,"Baseboard",-2.82f,.068f,-2.479f,2.36f,.136f,.042f,Frame,.005f);
            Detail(root,"Sill",-2.82f,.396f,-2.517f,2.36f,.045f,.357f,Oak,.009f);
            foreach(float x in new[]{-3.946f,-3.224f,-1.722f})
            {
                Detail(root,"Mullion",x,1.294f,-2.55f,.063f,1.75f,.14f,Dark,.006f);
                Detail(root,"Pressure cap",x,1.294f,-2.476f,.05f,1.75f,.012f,Frame,.003f);
            }
            foreach(float y in new[]{.446f,2.134f})
                Detail(root,"Transom",-2.82f,y,-2.55f,2.36f,.057f,.115f,Dark,.004f);
            Detail(root,"Shop window",-2.821f,1.29f,-2.552f,2.311f,1.678f,.01f,Glazing);
            Detail(root,"Window pelmet",-2.832f,2.279f,-2.439f,2.326f,.086f,.163f,Dark,.005f);
            Detail(root,"Linear diffuser",-2.832f,2.233f,-2.393f,2.273f,.012f,.026f,Warm);

            var pavement=Group(root,"Forecourt",Vector3.zero);
            Detail(pavement,"Brick pier",-.343f,1.36f,-3.068f,.33f,2.72f,.79f,Brick);
            Detail(pavement,"Plinth",-.343f,.124f,-3.068f,.36f,.248f,.81f,Frame,.008f);
            Detail(pavement,"Return",-4.17f,1.4f,-3.098f,.34f,2.8f,1.17f,Brick);
            Detail(pavement,"Canopy",-1.99f,2.662f,-3.444f,6.45f,.165f,1.725f,Dark,.012f);
            Detail(pavement,"Drip edge",-1.99f,2.582f,-4.305f,6.45f,.062f,.061f,Frame,.006f);
            for(int i=0;i<9;i++)
                Detail(pavement,"Cedar soffit",-1.99f,2.558f,-2.747f-.177f*i,6.37f,.04f,.169f,Counter,.005f);
            foreach(float x in new[]{-1.14f,-3.41f})
            {
                Round(pavement,"Recess",x,2.532f,-3.32f,.156f,.025f,Dark,0);
                Round(pavement,"Downlight",x,2.517f,-3.32f,.115f,.008f,Warm,0);
            }
            // Staggered 900 x 600 mm granite slabs meet the projected bicycle lane.
            Detail(pavement,"Subgrade",-2,-.086f,-4.158f,19,.116f,3.32f,Dark);
            for(int row=0;row<5;row++)
                for(int i=-10;i<=10;i++)
                    Detail(pavement,"Paver",-2+.9f*i+.45f*(row%2),-.021f,-2.80f-.6f*row,
                        .895f,.037f,.595f,Tile,.003f);
            Detail(pavement,"Mat surround",-1.1f,.001f,-3.34f,1.352f,.007f,1.51f,Rubber);
            Detail(pavement,"Entrance mat",-1.1f,.005f,-3.34f,1.31f,.007f,1.47f,Felt);
            Detail(pavement,"Drain",-2,-.005f,-5.545f,19,.007f,.086f,Frame);
            Detail(pavement,"Slot",-2,-.001f,-5.545f,19,.004f,.026f,Dark);
            Detail(pavement,"Kerb",-2,-.028f,-5.704f,19,.05f,.228f,Tile,.006f);
            var shadows=new Contacts();
            for(int i=-2;i<=2;i++)
            {
                float x=-3.06f+i*3.37f;
                shadows.Patch(x,-.001f,-5.63f,.167f,.167f,.083f,.11f,.73f);
                Round(pavement,"Post base",x,.026f,-5.63f,.167f,.056f,Dark,0);
                Round(pavement,"Bollard",x,.433f,-5.63f,.096f,.871f,Frame,0);
                Round(pavement,"Reflector",x,.74f,-5.63f,.099f,.046f,"DCAC54",0);
                Round(pavement,"Cap",x,.865f,-5.63f,.102f,.027f,Dark,0);
            }
            WalkableFrontage(pavement);
            Batch(pavement,"Paving");
            PlaceContacts(pavement,"Kerb contacts",shadows);
            CityBike(pavement);
            Avenue(pavement);
            Spot("Canopy key",new Vector3(-1.14f,2.48f,-3.32f),new Vector3(-.83f,0,-3.95f),"FFE5C8",4.5f,112,true);
            Spot("Window fill",new Vector3(-2.89f,2.13f,-2.75f),new Vector3(-2.57f,.68f,-.87f),"B6D8FF",3.7f,105,false);
            Spot("Twilight",new Vector3(-3.52f,3.52f,-6.78f),new Vector3(-3.34f,.18f,-4.75f),"BDD7FF",13.2f,123,true);
            Spot("Porch bounce",new Vector3(-1.43f,2.165f,-2.19f),new Vector3(-1.1f,1.12f,-3.42f),"F8E8DB",1.72f,110,false);
        }

        void WalkableFrontage(Transform t)
        {
            // One continuous tread, flush with the club. The paver seams and drain
            // stay visual only, so a sideways step cannot snag on the threshold.
            void Solid(string label,float x,float y,float z,float w,float h,float d)
            {
                var shape=Group(t,label,new Vector3(x,y,z)).gameObject.AddComponent<BoxCollider>();
                shape.size=new Vector3(w,h,d);
            }
            Solid("Forecourt floor",-3.18f,-.1f,-4.15f,8.1f,.2f,3.3f);
            Solid("Pier",-.343f,1.36f,-3.068f,.36f,2.72f,.81f);
            Solid("Shop return",-4.17f,1.4f,-3.098f,.34f,2.8f,1.17f);
            Solid("Cycle rack",-4.038f,.52f,-4.975f,1.77f,1.04f,.64f);

            // Continue the facade past the previously hidden edge of the room.
            Detail(t,"Upper storey",-2.1f,7.5f,-2.57f,19,9,.27f,Brick);
            Detail(t,"Cornice",-2.1f,3.04f,-2.712f,19,.12f,.125f,Frame);
            Detail(t,"Neighbour",-5.78f,1.5f,-2.605f,3.54f,3,.205f,Brick);
            Solid("Neighbour wall",-5.78f,1.5f,-2.605f,3.54f,3,.205f);
            // End the walk at the neighbouring passage doors. Their recesses line
            // up with both existing pedestrian endpoints, clear of the bike rack.
            foreach(float x in new[]{-7.12f,.73f})
            {
                Solid("Passage end",x,1.51f,-4.09f,.15f,3.02f,3.26f);
                Detail(t,"Passage",x,1.51f,-4.09f,.15f,3.02f,3.26f,Brick);
                float face=x+(x<0 ? .08f : -.08f);
                Detail(t,"Door surround",face,1.12f,-3.78f,.043f,2.24f,1.38f,Frame,.009f);
                Detail(t,"Passage doors",face,1.086f,-3.78f,.054f,2.172f,1.26f,Dark,.006f);
                foreach(float side in new[]{-1,1})
                    Detail(t,"Push bar",face,1.012f,-3.78f+side*.31f,.092f,.051f,.52f,Alloy,.006f);
                Detail(t,"Bulkhead",face,2.365f,-3.78f,.14f,.089f,.55f,Warm,.018f);
            }
            Solid("Kerb railing",-3.195f,.437f,-5.63f,7.85f,.874f,.102f);
            foreach(float y in new[]{.35f,.59f,.832f})
                Round(t,"Guard rail",-3.195f,y,-5.63f,y>.8f ? .048f : .026f,7.85f,Frame,0,90);

            // A left-facing information marker over the near end of reception.
            const float cx=-2.18f;
            Detail(t,"Desk sign",cx,2.315f,-.31f,.54f,.265f,.047f,Dark,.012f);
            foreach(float x in new[]{cx-.187f,cx+.187f})
                Detail(t,"Hanger",x,2.72f,-.31f,.012f,.56f,.012f,Frame);
            Round(t,"Info dot",cx+.136f,2.379f,-.339f,.034f,.013f,Opal);
            Detail(t,"Info stem",cx+.136f,2.289f,-.339f,.03f,.096f,.013f,Opal);
            Detail(t,"Desk arrow",cx-.062f,2.315f,-.339f,.21f,.024f,.013f,Trim);
            for(int side=-1;side<=1;side+=2)
                Detail(t,"Desk arrow",cx-.136f,2.315f+side*.032f,-.339f,.11f,.024f,.013f,Trim,0,0,side*42);
        }

        // Ground-project the lane at street level, then turn up at the opposite
        // building line. All vertices are fixed in world space as the player moves.
        void Avenue(Transform parent)
        {
            const int steps=144;
            const int columns=steps+1;
            const int rows=41;
            var vertices=new Vector3[columns*rows];
            var uv=new Vector2[vertices.Length];
            var indices=new int[steps*(rows-1)*6];
            int n=0;
            for(int row=0;row<rows;row++)
            {
                float r=2.73f+19.27f*Mathf.Pow(Mathf.Min(row/22f,1),1.68f);
                float h=-.036f+1.86f*Mathf.Max(0,row-22);
                for(int i=0;i<=steps;i++)
                {
                    float u=i/(float)steps;
                    float angle=(u-.5f)*Mathf.PI;
                    int v=row*columns+i;
                    vertices[v]=new Vector3(-2.06f-r*Mathf.Sin(angle),h,-2.52f-r*Mathf.Cos(angle));
                    // Crop begins 840 pixels below the top of the 8192 x 4096 sphere.
                    uv[v]=new Vector2(u,840f/2048+Mathf.Atan2(h-1.58f,r)*2/Mathf.PI);
                    if(i==steps || row==rows-1) continue;
                    indices[n++]=v; indices[n++]=v+columns; indices[n++]=v+1;
                    indices[n++]=v+1; indices[n++]=v+columns; indices[n++]=v+columns+1;
                }
            }
            var mesh=new Mesh {name="Street projection",vertices=vertices,uv=uv,triangles=indices};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            models.Add(mesh.name,mesh);
            var facade=Part(parent,"Evening avenue",mesh,"10141B").GetComponent<MeshRenderer>();
            facade.shadowCastingMode=ShadowCastingMode.Off;
            var mat=facade.sharedMaterial;
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",Resources.Load<Texture2D>("Surfaces/EveningAvenue"));
            mat.SetColor("_EmissionColor",new Color(1.02f,1.03f,1.05f));
            mat.SetFloat("_Smoothness",0);
        }

        void CityBike(Transform parent)
        {
            var t=Group(parent,"Cycle stand",new Vector3(-4.038f,0,-4.975f));
            t.localRotation=Quaternion.Euler(0,-14,0);
            Cord(t,"Sheffield stand",Frame,.024f,new Vector3(-.38f,0,-.123f),
                new Vector3(-.38f,.69f,-.123f),new Vector3(-.36f,.748f,-.123f),
                new Vector3(-.3f,.77f,-.123f),new Vector3(.3f,.77f,-.123f),
                new Vector3(.36f,.748f,-.123f),new Vector3(.38f,.69f,-.123f),new Vector3(.38f,0,-.123f));
            void Loop(string name,string finish,Vector3 centre,float radius,float thickness)
            {
                var path=new Vector3[49];
                for(int j=0;j<path.Length;j++)
                {
                    float a=Mathf.PI*j/24;
                    path[j]=centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                }
                Cord(t,name,finish,thickness,path);
            }
            const string paint="B45131";
            var crank=new Vector3(-.107f,.287f,0);
            var saddle=new Vector3(-.267f,.793f,0);
            var fork=new Vector3(.391f,.725f,0);
            foreach(int side in new[]{-1,1})
            {
                float x=.526f*side;
                var hub=new Vector3(x,.34f,0);
                Loop("Tyre"+side,Rubber,hub,.32f,.021f);
                Loop("Rim"+side,Frame,hub,.293f,.009f);
                Round(t,"Hub",x,.34f,0,.045f,.127f,Alloy);
                for(int j=0;j<10;j++)
                    Detail(t,"Spoke",x,.34f,0,.0026f,.579f,.0026f,Frame,0,0,j*18);
                var end=new Vector3(.526f,.34f,0)+Vector3.forward*.055f*side;
                Cord(t,"Fork"+side,paint,.014f,end,fork+Vector3.forward*.02f*side);
                var rear=end+Vector3.left*1.052f;
                Cord(t,"Stay"+side,paint,.012f,saddle,rear,crank+Vector3.forward*.045f*side);
            }
            Cord(t,"Down tube",paint,.022f,fork,crank,saddle,fork);
            Cord(t,"Seat post",Frame,.014f,saddle,new Vector3(-.305f,.931f,0));
            Detail(t,"Saddle",-.31f,.939f,0,.253f,.054f,.152f,Rubber,.025f);
            Cord(t,"Stem",Frame,.016f,fork,new Vector3(.325f,.962f,0),new Vector3(.429f,1.01f,0));
            Detail(t,"Bar",.429f,1.01f,0,.022f,.022f,.536f,Frame,.006f);
            foreach(int sign in new[]{-1,1})
            {
                Round(t,"Grip",.429f,1.01f,.238f*sign,.033f,.145f,Rubber);
                Detail(t,"Crank",-.107f,.287f+.081f*sign,.068f*sign,.026f,.179f,.019f,Alloy,.004f);
                Detail(t,"Pedal",-.107f,.287f+.161f*sign,.126f*sign,.081f,.023f,.112f,Rubber,.006f);
            }
            Loop("Chainring",Alloy,crank+Vector3.forward*.064f,.092f,.011f);
            Cord(t,"Chain",Dark,.005f,new Vector3(-.107f,.379f,.064f),new Vector3(-.54f,.37f,.064f),
                new Vector3(-.54f,.31f,.064f),new Vector3(-.107f,.195f,.064f));
            Batch(t,"Bicycle");
            var shade=new Contacts();
            foreach(float x in new[]{-.526f,.526f}) shade.Patch(x,-.001f,0,.136f,.047f,.021f,.119f,.76f);
            shade.Patch(0,-.001f,0,1.23f,.16f,.072f,.28f,.28f);
            PlaceContacts(t,"Bicycle contacts",shade);
        }
    }
}
