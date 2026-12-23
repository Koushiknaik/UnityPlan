#ifndef ALLIN1SPRITESHADERSRP_VERTEXPASS
#define ALLIN1SPRITESHADERSRP_VERTEXPASS

//An instanced sprite gets its Flip and Color per instance instead of in the vertices, before Unity 6 everywhere and on HDRP always
#if defined(UNITY_INSTANCING_ENABLED) && (UNITY_VERSION < 60000000 || defined(HDRP_PASS))
	UNITY_INSTANCING_BUFFER_START(PerDrawSprite)
		UNITY_DEFINE_INSTANCED_PROP(float4, unity_SpriteRendererColorArray)
		UNITY_DEFINE_INSTANCED_PROP(float2, unity_SpriteFlipArray)
	UNITY_INSTANCING_BUFFER_END(PerDrawSprite)
	#define ALLIN1_INSTANCED_SPRITE 1
#endif

v2f vert(appdata v)
{
	#if RECTSIZE_ON
		v.vertex.xyz += (v.vertex.xyz * (_RectSize - 1.0));
	#endif

		v2f o;
		UNITY_SETUP_INSTANCE_ID(v);
		UNITY_TRANSFER_INSTANCE_ID(v, o);
		UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
	#if ALLIN1_INSTANCED_SPRITE
		v.vertex.xy *= UNITY_ACCESS_INSTANCED_PROP(PerDrawSprite, unity_SpriteFlipArray);
	#endif
            	
	#if BILBOARD_ON
		//HDRP has no unity_CameraToWorld; its inverse view matrix has the same right and up axes
		#if defined(HDRP_PASS)
			half3x3 camToWorld = (half3x3)UNITY_MATRIX_I_V;
		#else
			half3x3 camToWorld = (half3x3)unity_CameraToWorld;
		#endif
		half3 camRight = mul(camToWorld, half3(1,0,0));
		half3 camUp = half3(0,1,0);
		#if BILBOARDY_ON
			camUp = mul(camToWorld, half3(0,1,0));
		#endif
		half3 localPos = v.vertex.x * camRight + v.vertex.y * camUp;

		#if UNITY_VERSION >= 60000000 && !defined(HDRP_PASS)
			localPos.xy *= unity_SpriteProps.xy;
		#endif
		o.vertex = TransformObjectToHClip(half4(localPos, 1).xyz);
	#else
		half3 localPos = v.vertex.xyz;
		#if UNITY_VERSION >= 60000000 && !defined(HDRP_PASS)
			localPos.xy *= unity_SpriteProps.xy;
		#endif
		o.vertex = TransformObjectToHClip(localPos);
	#endif
		o.uv = /*TRANSFORM_TEX(v.uv, _MainTex)*/v.uv * _MainTex_ScaleAndTiling.xy + _MainTex_ScaleAndTiling.zw;
		o.color = v.color;
	#if ALLIN1_INSTANCED_SPRITE
		half4 instanceColor = UNITY_ACCESS_INSTANCED_PROP(PerDrawSprite, unity_SpriteRendererColorArray);
		//Batching hands the vertices a linear color in Linear projects, the instance data stays sRGB
		#ifndef UNITY_COLORSPACE_GAMMA
			instanceColor.rgb = instanceColor.rgb * (instanceColor.rgb * (instanceColor.rgb * 0.305306011 + 0.682171111) + 0.012522878);
		#endif
		o.color *= instanceColor;
	#endif

		half2 center = half2(0.5, 0.5);
	#if ATLAS_ON
		center = half2((_MaxXUV + _MinXUV) / 2.0, (_MaxYUV + _MinYUV) / 2.0);
	#endif

	#if POLARUV_ON
		o.uv = v.uv - center;
	#endif

	#if ROTATEUV_ON
		half2 uvC = v.uv;
		half cosAngle = cos(_RotateUvAmount);
		half sinAngle = sin(_RotateUvAmount);
		half2x2 rot = half2x2(cosAngle, -sinAngle, sinAngle, cosAngle);
		uvC -= center;
		o.uv = mul(rot, uvC);
		o.uv += center;
	#endif

	#if OUTTEX_ON
		o.uvOutTex = CUSTOM_TRANSFORM_TEX(v.uv, _OutlineTex_ScaleAndTiling);
	#endif

	#if OUTDIST_ON
		o.uvOutDistTex = CUSTOM_TRANSFORM_TEX(v.uv, _OutlineDistortTex_ScaleAndTiling);
	#endif

	#if DISTORT_ON
		o.uvDistTex = CUSTOM_TRANSFORM_TEX(v.uv, _DistortTex_ScaleAndTiling);
	#endif

	#if FOG_ON
		o.fogCoord = 0;
		#if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
			o.fogCoord = ComputeFogFactor(o.vertex.z);
		#endif
	#endif

	o.positionWS = TransformObjectToWorld(v.vertex.xyz);


	return o;
}

#endif