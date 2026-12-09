// Full-screen halftone wipe for TransitionView: a grid of diamond dots that grow (cover) or shrink (reveal),
// sweeping from the top-left cell to the bottom-right cell. Put it on a stretched full-screen UI Image.
// The project has no URP asset assigned in Graphics settings, so this must NOT be tagged for UniversalPipeline.
Shader "Shroomfall/UIDotWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Dot Color", Color) = (0,0,0,1)
        _CellSize ("Cell Size (px)", Float) = 16
        _Progress ("Progress", Range(0,1)) = 0
        [Toggle] _Reverse ("Reverse (shrink to reveal)", Float) = 0
        _Spread ("Diagonal Spread", Range(0,0.95)) = 0.6
        _Steps ("Size Steps (0 = smooth)", Float) = 5
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            float _CellSize;
            float _Progress;
            float _Reverse;
            float _Spread;
            float _Steps;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // The Image is stretched over the screen, so uv * screen size = pixel position (origin bottom-left)
                float2 pixel = i.uv * _ScreenParams.xy;
                float2 grid = ceil(_ScreenParams.xy / _CellSize);
                float2 cell = floor(pixel / _CellSize);

                // 0 at the top-left cell, 1 at the bottom-right cell
                float diag = (cell.x + (grid.y - 1 - cell.y)) / max(grid.x + grid.y - 2, 1);

                // Each cell runs its own 0..1 animation, started later the further it is along the diagonal
                float t = saturate((_Progress - diag * _Spread) / (1 - _Spread));
                float size = _Reverse > 0.5 ? 1 - t : t;

                // Chunky pixel-art growth instead of a smooth one
                if (_Steps > 0)
                    size = round(size * _Steps) / _Steps;

                // Diamond: |x| + |y| reaches 1 at the cell corners, so size 1 fills the whole cell
                float2 local = frac(pixel / _CellSize) - 0.5;
                float covered = step(abs(local.x) + abs(local.y), size - 0.0001);

                return fixed4(_Color.rgb, _Color.a * covered);
            }
            ENDCG
        }
    }
}
