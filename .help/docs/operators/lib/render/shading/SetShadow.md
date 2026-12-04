# SetShadow

*in [Lib.render.shading](README.md)*

Renders a shadow map of the connected subgraph from a light, so that [DrawMesh] operators inside it receive cast shadows.

Put it below a [SpotLight] or [DirectionalLight] (FromLight mode) and the shadow follows that light. All draws in the subgraph cast shadows, but only [DrawMesh] receives them. The shadow pass draws depth only and hides gizmos. The ShadowMap output shows the depth map for checking resolution and range.

AKA: shadowmap, castshadow

See also: [DrawMesh], [SpotLight], [DirectionalLight]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | The scene that casts and receives shadows. |
| **Mode** (Int32) | FromLight: the shadow is cast from the light picked in SourceLight. Spot lights use their cone, directional lights cover AreaSize around LightTarget, point lights shine towards LightTarget within FieldOfView. Without a matching light it falls back to Manual.<br/><br/>Manual: the shadow is cast from LightPosition towards LightTarget within FieldOfView. |
| **SourceLight** (String) | The light that casts the shadow. "1st Light" is the light operator closest above, "2nd Light" the next one further up. Picking a light by name keeps the shadow on that light when other lights are added. |
| **ShadowColor** (Vector4) | Color that shadowed surfaces are blended towards. Alpha is the strength of the shadow, 0 disables it. |
| **ShadowBias** (Single) | How much deeper than the occluder a surface must be to count as shadowed. Increase it if lit surfaces show striped self-shadowing (acne). |
| **NormalOffset** (Single) | Moves the shadow lookup along the surface normal, in shadow map texels, so it scales with resolution, area and distance. Removes striped self-shadowing (acne); too large values detach shadows from their casters. |
| **Resolution** (Int32) | Width and height of the shadow map in pixels. Higher values give sharper shadows and cost more memory and fill rate. |
| **DepthRange** (Vector2) | Near and far distance of the shadow camera. Geometry outside this range casts no shadow; a tighter range gives more precise shadows. |
| **LightPosition** (Vector3) | Position the shadow is cast from in Manual mode, or when no matching light is found. |
| **LightTarget** (Vector3) | Point the shadow camera looks at in Manual mode and for point lights. For directional lights, the center of the area that receives shadows. |
| **FieldOfView** (Single) | Opening angle of the shadow camera in degrees, in Manual mode and for point lights. Spot lights use their cone. |
| **AreaSize** (Single) | Width and height, in world units, of the area around LightTarget that receives shadows from a directional light. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **ShadowMap** | T3.Core.DataTypes.Texture2D |

