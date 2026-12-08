// Gemeinsame Varianten für Schatten-, Tiefen- und Normalen-Pässe
#pragma target 4.5
#pragma multi_compile_instancing
#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
