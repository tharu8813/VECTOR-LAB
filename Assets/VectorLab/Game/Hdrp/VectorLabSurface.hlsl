// General HDRP Lit surface with smooth distance/shadow dissolve and optional camera-overlap filter.
#include "Assets/VectorLab/Game/Hdrp/VectorLabDissolve.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#ifdef SHADER_STAGE_RAY_TRACING
    LitSurface(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
#else
    LitSurface(input, V, posInput, surfaceData, builtinData);
#endif
    VectorLabApplyFade(posInput, surfaceData, builtinData);
    VectorLabApplyCamFilter(V, posInput, surfaceData, builtinData);
}
