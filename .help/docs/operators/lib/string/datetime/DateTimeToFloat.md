# DateTimeToFloat

*in [Lib.string.datetime](README.md)*

Converts a DateTime into a float like the normalized time of day (0..1), the day of the year, etc.

See also: [NowAsDateTime], [DateTimeToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (DateTime Required) | — |
| **OutputMapping** (Int32) | TimeOfDay_Hours: hours since midnight (0..24).<br/>TimeOfDay_Normalized: time of day from 0 to 1.<br/>DayOfTheYear: 1..366.<br/>DayOfTheMonths: 1..31. |
| **HourOffset** (Single) | Hours subtracted from the time before conversion, e.g. to shift time zones. |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.Single |

