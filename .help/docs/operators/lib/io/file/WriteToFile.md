# WriteToFile

*in [Lib.io.file](README.md)*

Writes the incoming string into a file on the local disk.

The file is written whenever the content or the path changes and is created if it does not exist yet. The path is a project asset address (e.g. MyProject:out/data.txt); writing into read-only packages like Lib is not allowed.

See also: [ReadFile], [RequestUrl], [FilesInFolder]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Content** (String) | Input / definition of the string that is being written into the file saved at the filepath |
| **Filepath** (String) | Address of the file that should be written, e.g. MyProject:out/FileName.txt. Missing folders are created. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |
| **OutFilepath** | System.String |

