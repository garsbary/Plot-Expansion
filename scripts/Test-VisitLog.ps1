#requires -Version 7.0
# Read-only. Treat archived extracts as partial evidence, never as full Player.log.
[CmdletBinding()]
param(
    [Parameter(Mandatory,Position=0,ParameterSetName="File")][string]$Log,
    [Parameter(Mandatory,ParameterSetName="Memory")][AllowEmptyString()][AllowEmptyCollection()][string[]]$InputLines,
    [string]$Section,
    [switch]$VisitsOnly,
    [switch]$M2Replay
)
$ErrorActionPreference = 'Stop'
$totals = @{ '通过'=0; '失败'=0; '无法判定'=0 }
function Report($status, $what) {
    $totals[$status]++
    "[$status] $what"
}

function Test-PurchaseProbe($lines, $label) {
    foreach ($day in 11,12,16,23) {
        $rows = @($lines -cmatch "^\[P0\] D$day ")
        $before = @($rows -cmatch ' before budget=')
        $tries = @($rows -cmatch ' attempt=')
        $intent = if ($day -eq 12) { ' refusal-start=True ' } else { ' inspection-intent-only ' }
        if ($rows -match 'guard failed|placement failed|medical blocked' -or
            $tries -cmatch 'bought=[1-9]|remains=False|can=True|buys=True|refused=False|unchanged=False' -or
            @($rows -cmatch $intent).Count -gt 1) {
            Report 失败 "$label D$day 购买或隔离异常"
            continue
        }
        if ($before.Count -ne 1 -or $tries.Count -ne 2 -or @($rows -cmatch $intent).Count -ne 1 -or
            @($rows -cmatch ' withdrawn=True ').Count -ne 2 -or @($rows -cmatch ' done=').Count -ne 1 -or
            $before[0] -cnotmatch ' before budget=(\d+) med=True narc=True (cash=\d+ native=-?\d+ favor=\d+ mask=\d+ early=\d+ last=\d+ line=\S* inspection=\S+)$') {
            Report 无法判定 "$label D$day 购买探针证据不全"
            continue
        }
        $budget,$state = $Matches[1],$Matches[2]
        $result = '通过'
        for ($i=0;$i -lt 2;$i++) {
            if ($tries[$i] -cnotmatch " attempt=$i hits=$($i+1) sameFrame=True refused=True buys=False can=False budget=(\d+) bought=0 remains=True other=\S+ unchanged=True (cash=.+)$") {
                $result = '无法判定'
            } elseif ($Matches[1] -cne $budget -or $Matches[2] -cne $state) {
                $result = '失败'
                break
            }
        }
        Report $result "$label D$day 同帧两次拒售及状态比对"
    }
}

function Test-M2Replay($lines, $label) {
    # Compare only the fixed three-visit smoke test, never infer UI or settlement.
    $pattern = '^\[M2\] f=(\d+) slot=(\d+) (menu=\d+ .+)$'
    $expected = @(Get-Content "$PSScriptRoot/../tests/reports/m2-interaction/evidence.txt" -Encoding utf8)
    $start = [array]::IndexOf($expected, '## m2b')
    if ($start -lt 0 -or $expected.Count -ne $start + 35) { throw 'M2 基准不完整' }
    $expected = $expected[($start+1)..($expected.Count-1)] -creplace $pattern, '$3'
    $events = @()
    $last = -1
    $slot = $null
    foreach ($line in ($lines -cmatch '^\[M2\]')) {
        if ($line -cnotmatch $pattern -or [long]$Matches[1] -lt $last -or ($null -ne $slot -and $slot -ne $Matches[2])) {
            Report 无法判定 "$label M2 格式、帧序或槽位异常"
            return
        }
        $last = [long]$Matches[1]
        $slot = $Matches[2]
        $event = $Matches[3]
        if ($event -like 'menu=0 created *') { $seen = @{}; $zero = $event -like '* rank=0' }
        if ($zero -and $event -match 'shown help=True|enter Help') { Report 失败 "$label 0 级开放求助"; return }
        if ($seen -is [hashtable] -and $event -match ' (preview Help|preview Handoff|dismiss|exit)$') {
            if ($seen[$Matches[1]]) { Report 失败 "$label 重复 $($Matches[1])"; return }
            $seen[$Matches[1]] = $true
        }
        $events += $event
    }
    if (($events -join "`n") -ceq ($expected -join "`n")) { Report 通过 "$label M2 三次来访事件顺序与预算符合基准" }
    else { Report 无法判定 "$label M2 回放不完整或路径不同，收到 $($events.Count) 条事件" }
}

function Test-Visit($rows, $label) {
    $events = @($rows.Event)
    $normal = $events[0] -like 'normal *'
    $issues = [Collections.Generic.List[string]]::new()
    $gaps = [Collections.Generic.List[string]]::new()
    $previousStage = $null
    $previous = -1
    foreach ($r in $rows) {
        if ($r.Frame -lt $previous) { $issues.Add("L$($r.Line) 帧倒序或混入其他进程") }
        $previous = $r.Frame
        $same = if ($r.Event -match ' (queued|detached)$') { 'False' } else { 'True' }
        if (!$r.Data.same) { $gaps.Add("L$($r.Line) 缺 same") }
        elseif ($r.Data.same -ne $same) { $issues.Add("L$($r.Line) $($r.Event) 实例引用异常") }
        if ($normal -ne ($r.Event -like 'normal *')) { $issues.Add("L$($r.Line) 普通顾客与伦事件混用") }
        if ($r.Event -eq 'menu bell' -and $previousStage -ne 'menu') {
            $gaps.Add("L$($r.Line) 缺按铃前菜单")
        }
        $previousStage = ($r.Event -split ' ')[0]
        if ($r.Event -in 'normal placed','buy placed') {
            if ($r.Data.selected -eq 'False' -or $r.Data.canSell -eq 'False' -or $r.Data.contraband -eq 'True') {
                $issues.Add("L$($r.Line) 购买样品选中、可售或违禁标记异常")
            } elseif ($r.Data.selected -ne 'True' -or $r.Data.canSell -ne 'True' -or $r.Data.contraband -ne 'False') {
                $gaps.Add("L$($r.Line) 缺购买样品标记")
            }
        }
        if ($r.Event -eq 'menu direct-return' -and $r.Data['direct-return'] -ne 'True') { $gaps.Add('缺返回结果') }
        if ($r.Text -match '(start|direct-return|explicit-return)=False') { $issues.Add("L$($r.Line) 对话启动失败") }
    }
    # Only collapse a complete empty-counter cancellation preceding the first placement.
    # Keep the original rows for identity, frame and side-effect checks.
    $cancel = [array]::IndexOf($events,'handoff empty-cancel')
    if ($cancel -ge 0) {
        if ($cancel -ge 3 -and $cancel + 3 -lt $events.Count -and
            ($events[($cancel-2)..($cancel+3)] -join '/') -eq 'handoff direct-ready/handoff bell/handoff empty-cancel/menu shown/menu start/handoff direct-ready' -and
            $rows[$cancel+2].Data.start -eq 'True' -and
            'handoff direct-placed' -notin $events[0..$cancel]) {
            $events = $events[0..($cancel-3)] + $events[($cancel+3)..($events.Count-1)]
            $label += ' 空台取消后重试'
        } else { $gaps.Add('缺完整空台取消和重试链') }
    }
    # This profile expects one food sale per fixture, not arbitrary multi-item gameplay.
    foreach ($group in ($events | Group-Object)) {
        if ($group.Count -gt 1 -and $group.Name -notmatch ' (bell|snapshot|after-button|after-sell)$' -and
            !($group.Name -eq 'menu shown' -and $group.Count -eq 2)) {
            $issues.Add("重复 $($group.Name) x$($group.Count)")
        }
    }
    $prefix = if ($normal) { 'normal' } else { 'opening' }
    $expected = @("$prefix queued","$prefix bound")
    if ($normal) {
        $expected += 'normal placed','normal detached'
        $before = $rows | Where-Object Event -eq 'normal placed' | Select-Object -First 1
        $after = $rows | Where-Object Event -eq 'normal detached' | Select-Object -First 1
        if ($before -and $after) {
            if ($before.Data.price -notmatch '^[1-9]\d*$') { $gaps.Add('缺普通成交价') }
            foreach ($key in 'cash','budget') {
                if ($before.Data[$key] -notmatch '^\d+$' -or $after.Data[$key] -notmatch '^\d+$') { $gaps.Add("缺 $key"); continue }
                $delta = if ($key -eq 'cash') { 1 } else { -1 }
                if ($before.Data.price -match '^[1-9]\d*$' -and
                    [long]$after.Data[$key] - [long]$before.Data[$key] -ne $delta * [long]$before.Data.price) {
                    $issues.Add("普通成交 $key 差值异常")
                }
            }
        }
        if ('normal bell' -notin $events) { $gaps.Add('普通离场缺按铃来源') }
        else { $expected = @('normal queued','normal bound','normal placed','normal bell','normal detached') }
    } else {
        if ('menu after-sell' -in $events) { $issues.Add('近况误调用出售') }
        $expected += 'buy opened','buy placed','buy bought'
        $sale = $rows | Where-Object Event -eq 'buy bought' | Select-Object -First 1
        $menus = @($rows | Where-Object Event -eq 'menu shown')
        $food = $rows | Where-Object Event -eq 'buy placed' | Select-Object -First 1
        if ($sale) {
            if ($food.Data.price -notmatch '^[1-9]\d*$' -or $food.Data.budget -notmatch '^\d+$' -or $sale.Data.bought -notmatch '^\d+$') {
                $gaps.Add('缺购买价格或预算')
            } elseif ($food.Data.price -ne $sale.Data.bought -or
                ($sale.Data.budget -match '^\d+$' -and [long]$food.Data.budget - [long]$sale.Data.bought -ne [long]$sale.Data.budget)) {
                $issues.Add('单件报价、扣款与余款不符')
            }
            if ($sale.Data.done -eq 'False') {
                $expected += 'buy bell'
                if ($sale.Data.budget -eq '0') { $issues.Add('余款路径预算为零') }
                $label += ' 购买按铃'
            } elseif ($sale.Data.done -eq 'True') {
                if ($sale.Data.budget -ne '0' -and $sale.Data.budget) { $issues.Add('耗尽路径仍有预算') }
                if ('buy bell' -in $events) { $gaps.Add('归零与铃重叠，不能证明自动转场') }
                $label += ' 预算耗尽'
            } else { $gaps.Add('缺 done') }
            if ($sale.Data.budget -notmatch '^\d+$') { $gaps.Add('缺购买预算') }
            if ($menus.Count -and $sale.Data.cash -match '^\d+$' -and $menus[0].Data.cash -match '^\d+$' -and $sale.Data.bought -match '^\d+$') {
                if ([long]$menus[0].Data.cash - [long]$sale.Data.cash -ne [long]$sale.Data.bought) { $issues.Add('购买入账差额异常') }
            } else { $gaps.Add('缺购买入账证据') }
        }
        $expected += 'menu shown'
        if ('handoff bought' -in $events) { $issues.Add('F-27 交接进入原版成交，非纯上缴') }
        if ('handoff after-sell' -in $events -and 'handoff bought' -notin $events) { $gaps.Add('尝试出售但缺成交回调') }
        if ('handoff direct-before' -in $events -or 'handoff direct-ready' -in $events) {
            $expected += 'handoff direct-ready','handoff direct-placed','handoff direct-before','handoff direct-after','menu shown','menu direct-return'
            $placed = $rows | Where-Object Event -eq 'handoff direct-placed' | Select-Object -First 1
            if ($placed.Data.contraband -eq 'False' -or ($placed.Data.intent -and $placed.Data.intent -ne 'DIALOGUE')) {
                $issues.Add('直收物品标签或对话意向异常')
            } elseif ($placed.Data.contraband -ne 'True' -or !$placed.Data.intent) { $gaps.Add('缺有效对话上柜证据') }
            foreach ($r in $rows) {
                if ($r.Event -eq 'handoff direct-after' -and $r.Data['count'] -ne '0') {
                    if ($r.Data['count'] -match '^[1-9]\d*$') { $issues.Add("L$($r.Line) 直收后柜台计数非零") }
                    else { $gaps.Add('缺直收结果计数') }
                }
            }
        } elseif ('handoff reopen' -in $events) {
            $expected += 'handoff reopen','handoff placed','handoff bought','menu shown'
        } else { $gaps.Add('缺上缴过程') }
        $expected += 'exit option','exit dismiss','exit detached'
        if ($events -match '^(opening|buy|menu|handoff) (dismiss|detached)$') { $issues.Add('选项前遣散或解绑') }
        if ($menus.Count) {
            $base = $menus[0]
            foreach ($key in 'cash','budget','crime','total','evidence','rep','future','feedback','queue') {
                foreach ($r in $rows) {
                    if ($r.Line -lt $base.Line) { continue }
                    if (!$r.Data.ContainsKey($key) -or ($r.Data[$key] -eq '' -and $key -notin 'crime','total','future')) {
                        $gaps.Add("L$($r.Line) 缺 $key"); break
                    }
                    if ($r.Data[$key] -cne $base.Data[$key]) { $issues.Add("L$($r.Line) 上缴期间 $key 改变"); break }
                }
            }
        }
    }
    # Missing evidence must not be turned into a contradiction by a later valid event.
    $at = 0
    foreach ($e in $events) {
        if ($e -notin $expected) { continue }
        if ($at -lt $expected.Count -and $e -eq $expected[$at]) { $at++; continue }
        $next = [array]::IndexOf($expected,$e,$at)
        if ($next -lt 0) { $issues.Add("重复或逆序 $e") }
        else { $gaps.Add("缺 $($expected[$at])"); $at = $next + 1 }
    }
    if ($at -lt $expected.Count) { $gaps.Add("流程未闭合，期望 $($expected[$at])") }
    if ($issues.Count) { Report 失败 "$label $($issues -join '，')" }
    elseif ($gaps.Count) { Report 无法判定 "$label $((($gaps | Select-Object -Unique) -join '，'))" }
    else { Report 通过 "$label 单件流程与快照一致" }
}

function Test-Session([string[]]$lines,$name,$offset) {
    $label = "[$name]"
    $visits = [ordered]@{}
    $bells = 0
    $bound = $null
    $warnings = @{}
    $i = $offset
    foreach ($line in $lines) {
        $i++
        if ($line -match '^\[S01\] f=(\d+) n=(\d+) (\w+) ([\w-]+)') {
            $frame,$id,$evt = [long]$Matches[1],$Matches[2],"$($Matches[3]) $($Matches[4])"
            if ($evt -eq 'idle snapshot') { continue }
            if ($evt -like '* bound') {
                if ($null -ne $bound) { Report 无法判定 "$label L$i 上一来访 n=$bound 未见解绑" }
                $bound = $id
            }
            if ($evt -like '* detached') { $bound = $null }
            $data = @{}
            foreach ($pair in [regex]::Matches($line,' (\w[\w-]*)=([^ ]*)')) { $data[$pair.Groups[1].Value]=$pair.Groups[2].Value }
            if (!$visits.Contains($id)) { $visits[$id] = @() }
            $visits[$id] += [pscustomobject]@{Frame=$frame;Line=$i;Event=$evt;Data=$data;Text=$line}
            if ($evt -eq 'menu bell' -and $data.same -eq 'True') { $bells++ }
        } elseif ($line -match '^\[S01\] f=') { Report 无法判定 "$label L$i 事件不完整" }
        elseif ($line -match '^(Invalid sprite entry\. Ensure all keys and sprites are assigned\.|Duplicate key detected: retired_farmer\. Entry skipped\.)$') {
            $warnings[$line]++
        } elseif ($line -match 'TEST_FAIL:|SIMULATION_TEST_FAILED|\b\w*Exception\b|\b(error|fatal|failed|warn(ing)?)\b|异常|失败|警告|Creating dummy GameItem') {
            if ($line -match '^\s*(Failed Allocations\.|\d+B: .*Failed count: \d+$)') { continue }
            if ($line -match 'TEST_FAIL:|SIMULATION_TEST_FAILED') { Report 失败 "$label L$i M1 模拟失败 $($line -replace '^.*?(TEST_FAIL:|SIMULATION_TEST_FAILED:)','')" }
            elseif ($line -match 'Plot Expansion|PlotExpansion|\[S01\]|plot_expansion' -and $line -notmatch '\bwarn(ing)?\b|警告') { Report 失败 "$label L$i 模组错误 $line" }
            elseif ($line -match 'Plot Expansion|PlotExpansion|\[S01\]|plot_expansion') { Report 无法判定 "$label L$i 模组警告 $line" }
            elseif ($line -match 'warn(ing)?|警告') { Report 无法判定 "$label L$i 来源未明警告 $line" }
            else { Report 无法判定 "$label L$i 待归因错误或异常 $line" }
        }
    }
    foreach ($w in $warnings.Keys) { "[历史背景提示] $label x$($warnings[$w]) $w" }
    if (@($lines -match '^\[S01\] new slot=').Count -gt 1 -or @($lines -match '^\[S01\] assigned=').Count -gt 1) {
        Report 无法判定 "$label 多会话日志，请按会话分段"
        return
    }
    if (!$VisitsOnly) {
        $missing = foreach ($token in '^\[Plot Expansion\]: Init：Plot Expansion v','^\[Plot Expansion\]: OnEnable：加载成功','^\[Plot Expansion\]: OnEnable：状态服务已创建','^\[Plot Expansion\]: OnEnable：已订阅(?:生命周期|\s*OnGameLoadedNormal / OnNewGameStarted 与 M3 调度钩子)','^\[ModLoader\]\s+Initialized: Plot Expansion v') {
            $hits = @($lines -match $token).Count
            if ($hits -ne 1) { "$token ($hits)" }
        }
        if ($missing) { Report 无法判定 "$label 加载初始化缺失或重复 $($missing -join '，')" }
        else { Report 通过 "$label 加载与初始化标记齐全" }
        if ($lines -cmatch '^\[P0\] D11 target=') { Test-PurchaseProbe $lines $label; return }
        if ($M2Replay) { Test-M2Replay $lines $label; return }
        $routes = @{ '预算耗尽'='buy bought=\d+ done=True '; '购买按铃'='buy bought=\d+ done=False '; '普通顾客'='normal bound ' }
        foreach ($route in $routes.Keys) {
            if (!($lines -match ('^\[S01\] f=\d+ n=\d+ ' + $routes[$route]))) { Report 无法判定 "$label 缺场景 $route" }
        }
    }
    if ($lines -cmatch '^\[P0\] D11 target=') { Test-PurchaseProbe $lines $label; return }
    if ($M2Replay) { Test-M2Replay $lines $label; return }
    foreach ($id in $visits.Keys) { Test-Visit $visits[$id] "$label n=$id" }
    if (!$visits.Count) { Report 无法判定 "$label 无来访证据" }
    elseif ($lines -match ' opening bound ') {
        if ($bells) { Report 通过 "$label 近况铃回调时同客 x$bells（离场另查）" }
        else { Report 无法判定 "$label 未观察近况按铃" }
    }
    if ($lines -match '读档完成') { Report 无法判定 "$label 已见读档标记，缺跨进程成对状态" }
}

try {
    if ($PSCmdlet.ParameterSetName -eq "Memory") { $lines = $InputLines }
    else { $lines = @(Get-Content -LiteralPath $Log -Encoding utf8) }
    $start = 0
    $name = 'Player.log'
    for ($i=0; $i -le $lines.Count; $i++) {
        if ($i -lt $lines.Count -and $lines[$i] -notmatch '^## ') { continue }
        if ($i -gt $start -and (!$Section -or $name -eq $Section)) {
            Test-Session $lines[$start..($i-1)] $name $start
        }
        if ($i -lt $lines.Count) { $name = ($lines[$i].Substring(3) -split ' \(')[0]; $start=$i+1 }
    }
    if (($totals.Values | Measure-Object -Sum).Sum -eq 0) { Report 无法判定 '文件为空或找不到指定分段' }
} catch { Report 无法判定 "读取或解析失败 $($_.Exception.Message)" }
"通过 $($totals['通过']) / 失败 $($totals['失败']) / 无法判定 $($totals['无法判定'])"
if ($totals['失败']) { exit 1 }
if ($totals['无法判定']) { exit 2 }
exit 0
