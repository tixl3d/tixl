# CountDown

*in [Lib.string.datetime](README.md)*

Formats the time span between now and LaunchTime as a string.

The sign is not shown, so the output works both for counting down to and up from a date.

See also: [NowAsDateTime], [DateTimeToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **LaunchTime** (String) | Target date and time, parsed with the system culture (e.g. 2026-12-31 20:00). Invalid values use today at midnight. |
| **Format** (String) | TimeSpan format string like dd\:hh\:mm\:ss. Literal characters must be escaped with a backslash. |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.String |

