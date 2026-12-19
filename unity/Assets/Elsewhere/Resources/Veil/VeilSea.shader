// The near sea (world.js seaMat): a disc that follows the camera, bent onto the sphere, with four octaves of
// drifting swell, the sky reflected by Fresnel, the sun's glitter, and the air on top. It fades out at its
// rim into the planet's far sea, and away as you climb past 16 km. The web reflected a little cube map of
// the sky; here the reflected sky is worked out from the same air, more coarsely (4 steps).
Shader "Elsewhere/VeilSea"
{
    Properties
    {
        _SeaDeep ("Sea deep", Vector) = (0.004, 0.03, 0.05, 0)
        _SeaShallow ("Sea shallow", Vector) = (0.02, 0.16, 0.17, 0)
        _ShellR ("Shell radius", Float) = 30000
        _DiscR ("Disc radius", Float) = 32000
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _SeaDeep, _SeaShallow; float _ShellR, _DiscR;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 L : TEXCOORD1; float3 T : TEXCOORD2; float3 S : TEXCOORD3; float r : TEXCOORD4; };
            V vert(A i)
            {
                V o;
                float3 p = bend(i.positionOS.xyz, _ShellR);
                float3 w = TransformObjectToWorld(p); o.w = w;
                o.r = length(i.positionOS.xz) / _DiscR;
                float3 ro = _WorldSpaceCameraPos - _VPC; float3 d = w - _WorldSpaceCameraPos;
                atmo(ro, normalize(d), length(d), 6, o.L, o.T);
                o.S = sunTrans(w - _VPC);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            float wv(float2 p) { return nz(p).b; }
            half4 frag(V i) : SV_Target
            {
                float3 up = normalize(i.w - _VPC);
                float3 t1 = normalize(cross(up, float3(0.0, 0.0, 1.0))); float3 t2 = cross(t1, up);
                float2 xz = i.w.xz;
                float dist = length(_WorldSpaceCameraPos - i.w);
                float k = 1.0 / (1.0 + dist / 900.0);
                float2 g = 0;
                float2 sc[4] = { float2(1.0 / 420.0, 0.9), float2(1.0 / 150.0, 0.55), float2(1.0 / 47.0, 0.35), float2(1.0 / 13.0, 0.2) };
                float2 dr[4] = { float2(0.011, 0.004), float2(-0.016, 0.01), float2(0.03, -0.022), float2(-0.05, -0.04) };
                [unroll] for (int j = 0; j < 4; j++)
                {
                    float2 q = xz * sc[j].x + dr[j] * _VTime;
                    float e = 1.0 / 512.0;
                    float h0 = wv(q), hx = wv(q + float2(e, 0.0)), hz = wv(q + float2(0.0, e));
                    float amp = sc[j].y * (j >= 2 ? k : 1.0);
                    g += float2(hx - h0, hz - h0) * amp * 512.0 * sc[j].x * 18.0;
                }
                g *= 1.0 / (1.0 + dist / 6000.0);
                float3 n = normalize(up - t1 * g.x - t2 * g.y);
                float3 Vv = normalize(_WorldSpaceCameraPos - i.w);
                float3 Rf = reflect(-Vv, n);
                if (dot(Rf, up) < 0.02) Rf = normalize(Rf + up * (0.02 - dot(Rf, up)));
                float fres = 0.02 + 0.98 * pow(1.0 - max(dot(n, Vv), 0.0), 5.0);
                float3 sL, sT; atmo(i.w - _VPC + up * 2.0, Rf, 1e12, 4, sL, sT);
                float3 sky = sL;
                float nl = max(dot(up, _VSunDir), 0.0);
                float3 body = lerp(_SeaDeep.rgb, _SeaShallow.rgb, 0.25 + 0.5 * pow(max(0.0, dot(n, _VSunDir) * 0.5 + 0.5 - dot(Vv, up) * 0.3), 3.0));
                float3 c = body * (i.S * _VSunI * nl / PI * 0.6 + skyAmbient(i.w - _VPC, up) * 0.5);
                c = lerp(c, sky, fres);
                float sp = max(dot(Rf, _VSunDir), 0.0);
                c += i.S * _VSunI * (pow(sp, 900.0) * 9.0 + pow(sp, 90.0) * 0.18) * step(0.0, dot(up, _VSunDir) + 0.02);
                float a = (1.0 - smoothstep(0.62, 1.0, i.r)) * (1.0 - smoothstep(16000.0, 26000.0, _VCamAlt));
                return half4(c * i.T + i.L, a);
            }
            ENDHLSL
        }
    }
}
