# FloatToString

*in [Lib.string.convert](README.md)*

Converts a float value into a string.

The Format input accepts a .NET composite format string. Examples for the value 1.2345:

{0:P1} -> 123.5 %
{0:000.000} -> 001.235
{0:0} -> 1
{0:G3} -> 1.23
need {0:0.0} cookies -> need 1.2 cookies

See also: [IntToString], [Vec3ToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Format** (String) | .NET composite format string like {0:0.00}. Empty uses the default formatting. |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.String |

