# 7032 Alternative ROMs v1.0.13, docs/SETUP.md sections 2.5 and 4.
# Keys are relative to the upstream checkout, values to the release directory.
function Get-7032Layout {
    $hashes = Get-Content -LiteralPath "$PSScriptRoot/7032-hashes.json" -Raw | ConvertFrom-Json -AsHashtable
    $common = '7tbasic3','boot_bas','boot_dos','subsys_c','kanji'
    $extra = 'initex','subsys_a','subsys_b','subsyscg','kanji2'
    foreach ($model in 'fm7','fm77av20ex') {
        $names = $common
        if ($model -eq 'fm77av20ex') { $names = $common + $extra }
        foreach ($name in $names) {
            $dest = switch ($name) {
                '7tbasic3' { 'fbasic30' }
                'initex'   { 'initiate' }
                default    { $name }
            }
            $file = "roms/$name.rom"
            [pscustomobject]@{ Source=$file; Path="bundled/7032/$model/$dest.rom"; SHA256=$hashes[$file] }
        }
    }
    foreach ($file in 'LICENSE','LICENSE-MIT.md','LICENSE-FONT.md') {
        [pscustomobject]@{ Source=$file; Path="licenses/7032AltROMs/$file"; SHA256=$hashes[$file] }
    }
}
