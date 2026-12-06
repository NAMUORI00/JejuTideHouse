using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class TideHouse
{
    static void DressSeabed(Material material)
    {
        string[] names = { "Tidal gravel color", "Tidal gravel normal", "Lava shelves color", "Lava shelves normal" };
        string[] slots = { "_Gravel", "_GravelBump", "_Lava", "_LavaBump" };
        for (int i = 0; i < names.Length; i++)
        {
            string path = Root + "Materials/" + names[i] + ".jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var type = (i % 2 == 0) ? TextureImporterType.Default : TextureImporterType.NormalMap;
            if (importer.textureType != type || importer.filterMode != FilterMode.Trilinear || importer.anisoLevel != 4 || importer.maxTextureSize != 1024)
            {
                importer.textureType = type;
                importer.maxTextureSize = 1024;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.SaveAndReimport();
            }
            material.SetTexture(slots[i], Load<Texture2D>(path));
        }
        material.SetTexture("_Coralline", Load<Texture2D>(Root + "Materials/Jeju coralline crust.png"));
        material.SetFloat("_Seabed", 1);
        EditorUtility.SetDirty(material);
    }

    // Sampling the safety polygon by chord keeps the visible rock toe in front of its collider.
    static Vector3 ReefRimPoint(float sector)
    {
        int segment = Mathf.FloorToInt(sector);
        return Vector3.Lerp(ReefPost(segment), ReefPost(segment + 1), sector - segment);
    }

    static void AddJejuLavaRim(List<Vector3> vertices, List<int> faces, List<Vector2> uv, List<Color32> cover)
    {
        const int samples = ReefSegments * 8, tiers = 8;
        int first = vertices.Count;
        var outward = new float[tiers];
        var levels = new float[tiers];
        for (int i = 0; i < samples; i++)
        {
            float sector = i / 8f;
            float angle = 2 * Mathf.PI * i / samples;
            var boundary = ReefRimPoint(sector);
            var radial = V(boundary.x - TideLocalViews.DiveCenterX, 0, boundary.z).normalized;
            float rough = Mathf.PerlinNoise(37 + boundary.x * .34f, 53 + boundary.z * .34f);
            float joint = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, .75f, rough));
            float swell = .5f + .5f * Mathf.Sin(3 * angle + .81f * Mathf.Cos(2 * angle));
            float eastGap = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(22, 5, Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 105))));
            float westGap = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(30, 6, Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 258))));
            float opening = Mathf.Max(eastGap, westGap);
            float height = Mathf.Lerp(2.30f + .72f*swell + .64f*rough - .78f*joint + .48f*Mathf.Sin(8*angle+.62f*Mathf.Sin(3*angle)), 1.02f + .16f*rough, opening);
            // The southern current crosses the rim here. Its submerged notch
            // leaves clear water above the sill for moon jellies on the ebb.
            float channel = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-11.0f,-13.1f,boundary.z))
                          * Mathf.SmoothStep(0,1,Mathf.InverseLerp(9.3f,11.0f,boundary.x))
                          * Mathf.SmoothStep(0,1,Mathf.InverseLerp(20.3f,18.6f,boundary.x));
            height = Mathf.Lerp(height,Mathf.Min(height,-3.33f-boundary.y),channel);
            height = Mathf.Min(height,-1.02f-boundary.y);
            float width = 1.0f + 1.28f*swell + .45f*rough;
            float crag = .30f + .35f*rough;
            outward[0] = -.80f - .37f*rough; levels[0] = -.14f;
            outward[1] = -.57f - .20f*rough; levels[1] = .25f;
            outward[2] = -.38f - .19f*joint; levels[2] = .60f;
            outward[3] = -.27f + .05f*rough; levels[3] = .88f - .10f*joint;
            outward[4] = crag;              levels[4] = 1;
            outward[5] = width;             levels[5] = .85f - .24f*joint;
            outward[6] = width + .71f;      levels[6] = .28f;
            outward[7] = width + 1.25f;     levels[7] = -.14f;
            for (int j = 0; j < tiers; j++)
            {
                var point = boundary + radial * outward[j];
                point.y = BedHeight(point.x, point.z) + levels[j]*height;
                vertices.Add(point);
                cover.Add(new Color32(255,255,255,255));
                uv.Add(new Vector2(point.x, point.z));
            }
        }
        for (int i = 0; i < samples; i++)
        {
            int here = first + i*tiers, next = first + (i+1)%samples*tiers;
            for (int j = 0; j < tiers-1; j++)
                faces.AddRange(new[]{here+j, here+j+1, next+j, next+j, here+j+1, next+j+1});
        }
    }


    static Mesh TidalShelf()
    {
        var vertices = new List<Vector3>();
        var faces = new List<int>();
        var uv = new List<Vector2>();
        var cover = new List<Color32>();
        var gravel = new Color32(0, 255, 255, 255);
        for (int z = 0; z <= 104; z++)
        for (int x = 0; x <= 104; x++)
        {
            float east = (x - 52) * 1.65f, north = (z - 52) * 1.65f;
            vertices.Add(V(east, BedHeight(east, north), north));
            uv.Add(new Vector2(east, north));
            cover.Add(gravel);
            if (x > 0 && z > 0)
            {
                int k = vertices.Count - 1;
                faces.AddRange(new[] { k-106, k-1, k, k-106, k, k-105 });
            }
        }

        // Two ledges shelter the two shoals. Low detached stones soften each toe.
        var random = new System.Random(82311);
        float Rand() => (float)random.NextDouble();
        void Lava(float x, float z, float width, float depth, float height, float yaw)
        {
            const int sides = 15;
            int start = vertices.Count;
            float[] knots = { .87f, 1f, .92f, .73f, .34f };
            float[] levels = { -.28f, .17f, .56f, .83f, .98f };
            var rim = new float[sides];
            float seed = Rand() * 6.28f;
            for (int i = 0; i < sides; i++) rim[i] = .92f + .14f * Rand();
            var rot = Quaternion.Euler(0, yaw, 0);
            float foot = BedHeight(x, z);
            var rock = new Color32(255, 255, 255, 255);
            for (int k = 0; k < levels.Length; k++)
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                float rib = rim[i] * knots[k] * (1 + .045f * Mathf.Sin(3*a + k + seed));
                var radial = rot * V(width * Mathf.Cos(a), 0, depth * Mathf.Sin(a));
                float shoulder = .12f * Mathf.Cos(a+.7f) + .08f * Mathf.Sin(3*a+seed) + .04f * Mathf.Cos(5*a-seed);
                float h = height * (levels[k] * (1f + shoulder) + .032f * Mathf.Sin(3*a+seed+k*.45f));
                Vector3 point = V(x, foot + h, z) + radial * rib + rot * V(-.16f * width * levels[k], 0, 0);
                vertices.Add(point);cover.Add(rock);
                uv.Add(new Vector2(point.x, point.z));
                if (k == 0) continue;
                int last = start + (k-1)*sides+i, next = start+(k-1)*sides+(i+1)%sides;
                faces.AddRange(new[] { last, last+sides, next, next, last+sides, next+sides });
            }
            int cap = vertices.Count;
            var summit = V(x,foot + height,z) + rot*V(-.19f*width,0,0);
            vertices.Add(summit);cover.Add(rock);uv.Add(new Vector2(summit.x,summit.z));
            for (int i = 0; i < sides; i++)
                faces.AddRange(new[]{cap,start+4*sides+(i+1)%sides,start+4*sides+i});
        }
        void Ledge(float x,float z,float yaw)
        {
            var side = Quaternion.Euler(0,yaw,0) * Vector3.right;
            var front = Quaternion.Euler(0,yaw,0) * Vector3.forward;
            Lava(x,z,1.87f,.92f,2.56f,yaw);
            var end = V(x,0,z) + side*1.52f - front*.18f;
            Lava(end.x,end.z,1.12f,.88f,1.58f,yaw+14);
            end = V(x,0,z) - side*1.40f;
            Lava(end.x,end.z,1.05f,.84f,1.09f,yaw-18);
            for (int i=0;i<13;i++)
            {
                float a = i*2.39996f;
                var toe = V(x,0,z)+side*(2.45f*Mathf.Cos(a))+front*(1.15f*Mathf.Sin(a));
                float r = .15f+.36f*Rand();
                Lava(toe.x,toe.z,r,r*(.52f+.28f*Rand()),r*(.45f+.40f*Rand()),Rand()*180);
            }
        }
        Ledge(11.91f,-5.65f,-46);
        Ledge(-1.62f,-5.38f,46);
        // Broken lava tongues recede behind the swimming lanes, with open channels
        // between the shelves instead of a continuous wall on the horizon.
        void Shelf(float x,float z,float yaw,float length,float height)
        {
            var along=Quaternion.Euler(0,yaw,0)*Vector3.right;
            var normal=Vector3.Cross(along,Vector3.up);
            for(int i=0;i<6;i++)
            {
                float u=i/5f;
                var toe=V(x,0,z)+along*((u-.5f)*length)+normal*(.9f*Mathf.Sin(u*5+1)+.35f*Rand());
                float crest=.40f+.60f*Mathf.Sin((.12f+.79f*u)*Mathf.PI);
                Lava(toe.x,toe.z,length*(.13f+.04f*Rand()),1.12f+.78f*Rand(),height*crest*(.83f+.33f*Rand()),yaw-14+28*Rand());
                toe+=normal*(1.1f+.65f*Rand());
                Lava(toe.x,toe.z,.87f+Rand(),.67f+.52f*Rand(),.23f+.32f*crest,yaw+25);
            }
        }
        Shelf(23.35f,-13.30f,31,10.3f,2.15f);
        Shelf(21.9f,2.4f,-42,9.5f,1.68f);
        Shelf(14.5f,12.7f,-19,8.7f,2.04f);
        Shelf(7.2f,-18.6f,-12,8.2f,1.48f);
        Shelf(-8.2f,-18.4f,19,9.1f,1.70f);
        Shelf(-17.0f,-8.2f,-47,9.4f,2.14f);
        Shelf(-15.7f,9.5f,53,10.7f,1.68f);
        Shelf(-3.3f,18.8f,-16,9.8f,1.87f);
        // Mesh rings follow the crown of an eroded lava bridge. The passage beneath
        // the crown is open in the collision mesh as well as in the silhouette.
        var bridge=V(23.1f,0,-3.95f);
        var span=V(.15f,0,.989f);
        var depth=Vector3.Cross(Vector3.up,span);
        int firstRing=vertices.Count;
        const int rings=17, facets=10;
        for(int i=0;i<rings;i++){
            float t=i/(rings-1f),a=Mathf.PI*(1f-t),arch=Mathf.Max(0,Mathf.Sin(a));
            var center=bridge+span*(2.95f*Mathf.Cos(a)+.64f*arch)+depth*(.46f*Mathf.Sin(t*4.7f));
            center.y=BedHeight(center.x,center.z)-.38f+3.34f*Mathf.Pow(arch,.74f)+.21f*Mathf.Sin(t*7.3f)*arch;
            var outward=(span*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a)).normalized;
            for(int j=0;j<facets;j++){
                float b=2*Mathf.PI*j/facets,grain=.96f+.07f*Mathf.Sin(i*1.92f+j*.95f)+.04f*Mathf.Cos(i+j*2.32f);
                float rib=.53f+.27f*Mathf.Pow(1-arch,2)+.24f*Mathf.Sin(5.4f*t+.35f)+.13f*Mathf.Cos(14.5f*t);
                float radial=Mathf.Sign(Mathf.Cos(b))*Mathf.Pow(Mathf.Abs(Mathf.Cos(b)),.57f);
                float front=Mathf.Sign(Mathf.Sin(b))*Mathf.Pow(Mathf.Abs(Mathf.Sin(b)),.56f);
                var pt=center+grain*(outward*(radial*rib)+depth*(front*(.75f+.56f*(1-arch)+.17f*Mathf.Sin(t*12))));
                vertices.Add(pt);cover.Add(new Color32(255,255,255,255));uv.Add(new Vector2(pt.x,pt.z));
                if(i==0)continue;
                int prev=firstRing+(i-1)*facets+j,next=firstRing+(i-1)*facets+(j+1)%facets;
                faces.AddRange(new[]{prev,prev+facets,next,next,prev+facets,next+facets});
            }
        }
        for(int side=-1;side<=1;side+=2){
            var foot=bridge+span*(side*3.05f);
            Lava(foot.x,foot.z,1.55f,1.05f,.88f,68+side*14);
            var abutment=foot+span*(side*.27f)+depth*(side*.49f);
            Lava(abutment.x,abutment.z,1.13f,1.52f,side<0?2.10f:1.64f,63);
            abutment+=span*(side*1.43f);
            Lava(abutment.x,abutment.z,1.45f,1.11f,1.12f,52);
        }
        // Low, discontinuous reef outside the walkable bank gives the horizon depth.
        Shelf(31.8f,5.9f,-29,12.8f,1.26f);
        Shelf(35.4f,-14.7f,31,10.4f,1.35f);
        Shelf(-26.3f,7.3f,62,9.6f,1.38f);
        Shelf(-6.7f,25.4f,-18,12.5f,1.21f);
        Shelf(6.4f,-27.6f,13,10.2f,1.12f);
        // Staggered lava flow fronts enter the basin obliquely. Each breaks the
        // outline before the next section of the outer shelf comes into sight.
        Shelf(4.8f,14.5f,23,9.6f,1.81f);
        Shelf(-6.3f,12.8f,-16,6.9f,2.29f);
        Shelf(-13.6f,3.3f,78,7.3f,1.97f);
        Shelf(-9.3f,-14.2f,24,5.4f,1.25f);
        Shelf(4.5f,-17.35f,4,5.9f,1.43f);
        Shelf(19.4f,8.2f,-48,6.5f,1.74f);
        Shelf(37.4f,-3.3f,66,8.4f,2.26f);
        Shelf(44.5f,-8.8f,-12,10.4f,1.69f);
        Shelf(-29.0f,-7.6f,-55,9.1f,1.81f);
        AddJejuLavaRim(vertices, faces, uv, cover);
        var mesh = SaveMesh("Shallow bank",vertices,faces);
        mesh.SetUVs(0,uv);mesh.SetColors(cover);
        return mesh;
    }
}

