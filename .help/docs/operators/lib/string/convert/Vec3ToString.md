# Vec3ToString

*in [Lib.string.convert](README.md)*

Converts a Vector3 into a string.

The Format input is a .NET composite format string, where {0}, {1} and {2} are X, Y and Z. "\n" inserts line breaks. Examples:

({0:F2}, {1:F2}, {2:F2}) -> (0.00, 1.00, 2.00)

X: {0,7:F2}\nY: {1,7:F2}\nZ: {2,7:F2} ->
X:    1.50
Y:    2.50
Z:    3.50

See also: [FloatToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Vector** (Vector3) | — |
| **Format** (String) | Composite format with {0}, {1}, {2} for X, Y, Z. Empty shows each component on its own line. |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.String |

