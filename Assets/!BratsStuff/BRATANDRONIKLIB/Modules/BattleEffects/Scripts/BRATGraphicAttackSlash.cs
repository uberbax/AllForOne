using UnityEngine;
using UnityEngine.UI;

namespace BRATANDRONIKLIB
{
    // Animated, tapered ribbons drawn in the world-space preview canvas.
    public sealed class BRATGraphicAttackSlash : MaskableGraphic
    {
        public enum Stroke { Cross, Crescent, Claws }
        public Stroke stroke;
        [Min(.05f)] public float seconds = .34f;
        private float age;
        private bool alternate;

        public void Begin(bool secondHit)
        {
            age = 0f;
            alternate = secondHit;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            age += Time.unscaledDeltaTime;
            if (age >= seconds) { Destroy(gameObject); return; }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float t = Mathf.Clamp01(age / seconds);
            if (stroke == Stroke.Crescent)
            {
                Ribbon(mesh, new(-.40f,.51f),new(.44f,.40f),new(.23f,-.47f),.102f,t,0);
                Ribbon(mesh, new(-.38f,.53f),new(.52f,.40f),new(.33f,-.38f),.014f,t,.05f);
            }
            else if (stroke == Stroke.Claws)
            {
                for(int i=0;i<3;i++)
                {
                    float x = (i-1)*.16f;
                    Ribbon(mesh,new(x+.15f,.48f-.05f*i),new(x+.13f,.03f),new(x-.14f,-.40f-.04f*i),.046f,t,.032f*i);
                }
            }
            else
            {
                float sign = alternate ? -1f : 1f;
                Ribbon(mesh,new(-.46f,.38f*sign),new(-.05f,.10f*sign),new(.46f,-.43f*sign),.045f,t,0);
                Ribbon(mesh,new(-.32f,-.44f*sign),new(.03f,-.05f*sign),new(.35f,.42f*sign),.035f,t,.075f);
                Ribbon(mesh,new(-.40f,.43f*sign),new(-.05f,.18f*sign),new(.24f,-.14f*sign),.009f,t,.05f);
            }
        }

        private void Ribbon(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,float width,float time,float delay)
        {
            float t = Mathf.Clamp01((time-delay)/(1f-delay));
            float tip = Mathf.Min(1f,t*3.4f);
            float tail = Mathf.Clamp01((t-.56f)/.44f);
            if (tip <= tail) return;
            float alpha = 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1f,t));
            float size = rectTransform.rect.height;
            Color edge = color; edge.a = 0;
            Color shine = Color.Lerp(color,Color.white,.77f); shine.a = alpha;
            Color mid = color; mid.a = alpha*.78f;
            const int steps=32;
            int start=mesh.currentVertCount;
            for(int i=0;i<=steps;i++)
            {
                float u=Mathf.Lerp(tail,tip,i/(float)steps);
                Vector2 point=Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(b,c,u),u)*size;
                Vector2 tangent=Vector2.Lerp(b-a,c-b,u).normalized;
                Vector2 normal=new Vector2(-tangent.y,tangent.x);
                float taper=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),.74f);
                Vector2 extent=normal*(size*width*taper);
                mesh.AddVert(point-extent*1.65f,edge,Vector2.zero);
                mesh.AddVert(point-extent*.47f,mid,Vector2.zero);
                mesh.AddVert(point,shine,Vector2.zero);
                mesh.AddVert(point+extent*.31f,mid,Vector2.zero);
                mesh.AddVert(point+extent*1.45f,edge,Vector2.zero);
                if(i==0)continue;
                int first=start+(i-1)*5;
                for(int strip=0;strip<4;strip++)
                {
                    int j=first+strip;
                    mesh.AddTriangle(j,j+1,j+5);
                    mesh.AddTriangle(j+1,j+6,j+5);
                }
            }
        }
    }
}


