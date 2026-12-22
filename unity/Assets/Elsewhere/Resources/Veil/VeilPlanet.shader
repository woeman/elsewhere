// The planet as seen from altitude (world.js planetMat): seas and land masses from the noise texture,
// sun glint, clouds and two spiral storms with lightning, city lights on the night side, all under the
// same air. Also the far sea beyond the near disc.
Shader "Elsewhere/VeilPlanet"
{
    Properties
    {
        _SeaDeep ("Sea deep", Vector) = (0.004, 0.03, 0.05, 0)
        _SeaShallow ("Sea shallow", Vector) = (0.02, 0.16, 0.17, 0)
        _Sand ("Sand", Vector) = (0.62, 0.52, 0.36, 0)
        _Grass ("Grass", Vector) = (0.16, 0.24, 0.09, 0)
        _Rock ("Rock", Vector) = (0.24, 0.21, 0.19, 0)
        _City ("City lights", Vector) = (1.0, 0.62, 0.28, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _SeaDeep, _SeaShallow, _Sand, _Grass, _Rock, _City;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 L : TEXCOORD1; float3 T : TEXCOORD2; float3 S : TEXCOORD3; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz); o.w = w;
                float3 ro = _WorldSpaceCameraPos - _VPC; float3 d = w - _WorldSpaceCameraPos;
                atmo(ro, normalize(d), length(d), 8, o.L, o.T);
                o.S = sunTrans(normalize(w - _VPC) * (PR + 20.0));
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            float tri(float3 P, float3 w, float sc, int ch)
            {
                float4 a = nz(P.xz * sc), b = nz(P.zy * sc + 0.3), c = nz(P.xy * sc + 0.7);
                return ch == 1 ? a.g * w.y + b.g * w.x + c.g * w.z : (ch == 2 ? a.b * w.y + b.b * w.x + c.b * w.z : a.a * w.y + b.a * w.x + c.a * w.z);
            }
            float triCloud(float3 P, float3 w) { return cloudCov(P.xz) * w.y + cloudCov(P.zy + 900.0) * w.x + cloudCov(P.xy + 1700.0) * w.z; }
            float storm(float3 N, float3 S, float id, out float eye)
            {
                float3 t1 = normalize(cross(S, float3(0.0, 1.0, 0.13))); float3 t2 = cross(S, t1);
                float2 q = float2(dot(N, t1), dot(N, t2)); float r = length(q);
                eye = 0.0;
                if (dot(N, S) < 0.8) return 0.0;
                float th = atan2(q.y, q.x) + log(r + 0.002) * 3.2 - _VTime * 0.05;
                float arms = 0.5 + 0.5 * sin(th * 2.0 + nz(q * 3.0 + id).b * 4.0);
                eye = smoothstep(0.02, 0.008, r);
                return smoothstep(0.34, 0.03, r) * (0.35 + 0.75 * arms) * (1.0 - eye);
            }
            half4 frag(V i) : SV_Target
            {
                float3 N = normalize(i.w - _VPC);
                float3 P = _VPC + N * PR;
                float3 w = pow(abs(N), 6.0); w /= w.x + w.y + w.z;
                float3 Vv = normalize(_WorldSpaceCameraPos - i.w);
                float nl = dot(N, _VSunDir);
                float landV = tri(P, w, 1.0 / 90000.0, 1);
                float det = tri(P, w, 1.0 / 9000.0, 2);
                float land = smoothstep(0.7, 0.72, landV + (det - 0.5) * 0.12);
                float3 sea = lerp(_SeaDeep.rgb, _SeaShallow.rgb, smoothstep(0.55, 0.7, landV) * 0.8);
                float3 grd = lerp(_Sand.rgb, _Grass.rgb, smoothstep(0.72, 0.76, landV));
                grd = lerp(grd, _Rock.rgb, smoothstep(0.55, 0.8, det) * smoothstep(0.78, 0.85, landV));
                float3 alb = lerp(sea, grd * (0.8 + det * 0.4), land);
                float3 E = i.S * _VSunI * max(nl, 0.0);
                float3 col = alb * (E / PI + skyAmbient(N * PR, N) * 0.6);
                float3 H = normalize(_VSunDir + Vv);
                float fres = 0.02 + 0.98 * pow(1.0 - max(dot(N, Vv), 0.0), 5.0);
                col += (1.0 - land) * i.S * _VSunI * (pow(max(dot(N, H), 0.0), 220.0) * 1.2 + pow(max(dot(N, H), 0.0), 18.0) * 0.02) * fres * 6.0 * step(0.0, nl);
                float cov = triCloud(P, w);
                float cl = smoothstep(0.6, 0.82, cov) * 0.92;
                float e1, e2;
                float s1 = storm(N, normalize(float3(0.62, 0.55, -0.56)), 0.3, e1);
                float s2 = storm(N, normalize(float3(-0.35, -0.2, 0.92)), 0.7, e2);
                float st = max(s1, s2);
                cl = max(cl, st);
                cl *= 1.0 - max(e1, e2);
                float night = smoothstep(0.04, -0.16, nl);
                float spk = tri(P, w, 1.0 / 2200.0, 3);
                float3 lights = _City.rgb * spk * land * smoothstep(0.73, 0.8, landV) * night * 2.2;
                lights += _City.rgb * 0.25 * land * night * smoothstep(0.75, 0.9, landV) * det;
                col += lights * (1.0 - cl * 0.85);
                float3 cE = E * (0.75 + 0.25 * det);
                float3 cloudC = 0.95 * (cE / PI * 1.15 + skyAmbient(N * PR, N) * 0.8);
                float flash = step(0.93, h11(floor(_VTime * 7.0) + (s1 > s2 ? 3.0 : 8.0))) * st * night;
                cloudC += float3(0.6, 0.7, 1.0) * flash * 1.5 * smoothstep(0.4, 0.9, nz(N.xz * 40.0 + _VTime).b);
                col = lerp(col, cloudC, cl);
                return half4(col * i.T + i.L, 1);
            }
            ENDHLSL
        }
    }
}
