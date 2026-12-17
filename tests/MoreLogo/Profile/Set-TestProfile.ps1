param([string]$Run, [switch]$Campaign)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Run 'Mad Games Tycoon 2_Data/Managed'
$profile = Join-Path $Run 'profile'
$artifacts = Join-Path (Split-Path (Split-Path (Split-Path $PSScriptRoot))) 'artifacts'
if ((Split-Path $Run) -ne $artifacts -or (Split-Path $Run -Leaf) -notmatch '^logos-[a-f0-9]{32}$') {
    throw 'Expected temporary logo test directory'
}
foreach ($dir in $Run, $profile, (Split-Path $managed), $managed) {
    if ((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Unexpected link: $dir"
    }
}
$helper = Join-Path (Split-Path $PSScriptRoot) 'bin/Release/net472/TestProfile.dll'
Copy-Item -LiteralPath $helper -Destination $managed
$prefs = [Mono.Cecil.ModuleDefinition]::ReadModule($helper)
$methods = $prefs.GetType('SessionPrefs').Methods
$guards = @('settingsScript.SaveSettings', 'mainScript.RenameOldSaves',
    'achiementScript.SetAchivement', 'achiementScript.ResetAchivements')
if (!$Campaign) { $guards += 'savegameScript.Save' }
try {
    foreach ($dll in 'Assembly-CSharp','Assembly-CSharp-firstpass','Mgs.Player') {
        $file = "$managed/$dll.dll"
        $stream = [IO.MemoryStream]::new([IO.File]::ReadAllBytes($file))
        $module = [Mono.Cecil.ModuleDefinition]::ReadModule($stream)
        try {
            if ($dll -eq 'Assembly-CSharp') {
                foreach ($guard in $guards) {
                    $type, $method = $guard.Split('.')
                    $target = $module.GetType($type).Methods.Where({$_.Name -eq $method})
                    if ($target.Count -ne 1 -or $target[0].ReturnType.FullName -ne 'System.Void') {
                        throw "Unexpected signature: $guard"
                    }
                    $target[0].Body.Instructions.Insert(0,
                        [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret))
                }
            }
            $paths = 0
            foreach ($type in $module.GetTypes()) {
                foreach ($method in $type.Methods) {
                    if (!$method.HasBody) {continue}
                    foreach ($op in $method.Body.Instructions) {
                        if ($op.OpCode.Code -ne 'Call') { continue }
                        if ($op.Operand.Name -eq 'get_persistentDataPath') {
                            $op.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldstr
                            $op.Operand = $profile
                            $paths++
                        } elseif ($op.Operand.DeclaringType.FullName -eq 'UnityEngine.PlayerPrefs') {
                            $original = $op.Operand.FullName.Replace('UnityEngine.PlayerPrefs::',
                                'SessionPrefs::')
                            $replacement = $methods.Where({$_.FullName -ceq $original})
                            if ($replacement.Count -ne 1) { throw "Unsupported call: $original" }
                            $op.Operand = $module.ImportReference($replacement[0])
                        }
                    }
                }
            }
            if (!$paths) { throw "No profile path found in $dll" }
            $module.Write($file)
        } finally { $module.Dispose(); $stream.Dispose() }
    }
} finally { $prefs.Dispose() }
