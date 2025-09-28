[CmdletBinding()]
param()

$plantuml = "C:\Users\DanielL\Downloads\PlantUML\plantuml.jar"

$diagrams = @(
  "Builders.plantuml"
  "ConditionalStep.plantuml"
  "ContextPassing.plantuml"
  "ParallelStep.plantuml"
  "SimpleStep.plantuml"
  "StepTypes.plantuml"
  "TransformStep.plantuml"
  "TransformStepRemove.plantuml"
  "WorkflowDesign.plantuml"
  "SimpleWorkflowDesign.plantuml"
)

$settings = New-Object System.Xml.XmlWriterSettings
$settings.Indent = $true
$settings.NewLineOnAttributes = $true

foreach ($diagram in $diagrams) {
  Write-Verbose "Generating diagrams in $diagram"
  & java -jar $plantuml -charset UTF-8 -svg $diagram
}

# format svg files for easier diffing
$svgs = Get-ChildItem -Filter *.svg
foreach ($svg in $svgs) {
  Write-Verbose "Formatting $($svg.FullName)"
  $xml = [xml](Get-Content $svg.FullName)
  $w = [System.Xml.XmlWriter]::Create($svg.FullName, $settings)
  $xml.Save($w)
  $w.Dispose()
}
