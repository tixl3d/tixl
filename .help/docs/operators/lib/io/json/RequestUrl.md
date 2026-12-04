# RequestUrl

*in [Lib.io.json](README.md)*

Loads a URL and outputs the source text as a string.

The string contains the same text a browser shows with "View Page Source".

See also: [PickStringPart], [LoadImageFromUrl], [GetAttributeFromJsonString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Url** (String) | Defines the URL which should be contacted<br/>e.g. https://cataas.com/cat |
| **TriggerRequest** (Boolean) | Triggers a refresh of the defined URL to update the result |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |

