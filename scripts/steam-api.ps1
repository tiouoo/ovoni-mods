# Steamworks.NET and its matching native library ship with the Windows game.
function Connect-SteamWorkshop([string]$GameDir) {
    if (!$IsWindows -or ![Environment]::Is64BitProcess) {
        throw '请在 Windows 64 位 PowerShell 7 中发布。'
    }
    $data = Join-Path (Resolve-Path -LiteralPath $GameDir).Path 'OxygenNotIncluded_Data'
    $null = [Reflection.Assembly]::LoadFrom("$data/Managed/com.rlabrecque.steamworks.net.dll")
    $native = [Runtime.InteropServices.NativeLibrary]::Load("$data/Plugins/x86_64/steam_api64.dll")
    $previous = $env:SteamAppId
    try {
        $env:SteamAppId = '457140'
        if (![Steamworks.SteamAPI]::Init()) {
            throw 'Steam 初始化失败。请启动 Steam 并登录拥有《缺氧》的账号。'
        }
    }
    finally {
        $env:SteamAppId = $previous
        [Runtime.InteropServices.NativeLibrary]::Free($native)
    }
    if ([Steamworks.SteamUtils]::GetAppID().m_AppId -ne 457140 -or ![Steamworks.SteamUser]::BLoggedOn()) {
        [Steamworks.SteamAPI]::Shutdown()
        throw '请确认 Steam 已联网并使用《缺氧》App ID 457140。'
    }
}

function Disconnect-SteamWorkshop {
    [Steamworks.SteamAPI]::Shutdown()
}

# Poll the individual call. Running the global callback dispatcher would consume its result.
function Wait-SteamResult($Call, [type]$ResultType) {
    if (!$Call.m_SteamAPICall) { throw "Steam 未接受 $($ResultType.Name) 请求。" }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $failed = $false
    while (![Steamworks.SteamUtils]::IsAPICallCompleted($Call, [ref]$failed)) {
        if ($timer.Elapsed.TotalMinutes -gt 10) {
            throw "等待 $($ResultType.Name) 超时。请先检查工坊条目，再决定是否重试。"
        }
        Start-Sleep -Milliseconds 150
    }
    $size = [Runtime.InteropServices.Marshal]::SizeOf([Activator]::CreateInstance($ResultType))
    $buffer = [Runtime.InteropServices.Marshal]::AllocHGlobal($size)
    try {
        if ($failed -or ![Steamworks.SteamUtils]::GetAPICallResult(
            $Call, $buffer, $size, $ResultType::k_iCallback, [ref]$failed) -or $failed) {
            throw "Steam 请求失败：$([Steamworks.SteamUtils]::GetAPICallFailureReason($Call))"
        }
        $result = [Runtime.InteropServices.Marshal]::PtrToStructure($buffer, [type]$ResultType)
        if ($result.m_eResult -ne [Steamworks.EResult]::k_EResultOK) {
            throw "$($ResultType.Name) 失败：$($result.m_eResult)"
        }
        return $result
    }
    finally {
        [Runtime.InteropServices.Marshal]::FreeHGlobal($buffer)
    }
}

function Assert-SteamItemOwner([uint64]$ItemId) {
    $id = [Steamworks.PublishedFileId_t]::new($ItemId)
    $query = [Steamworks.SteamUGC]::CreateQueryUGCDetailsRequest(@($id), 1)
    try {
        $call = [Steamworks.SteamUGC]::SendQueryUGCRequest($query)
        $result = Wait-SteamResult $call ([Steamworks.SteamUGCQueryCompleted_t])
        $item = [Steamworks.SteamUGCDetails_t]::new()
        if ($result.m_unNumResultsReturned -ne 1 -or
            ![Steamworks.SteamUGC]::GetQueryUGCResult($query, 0, [ref]$item) -or
            $item.m_eResult -ne [Steamworks.EResult]::k_EResultOK -or
            $item.m_nPublishedFileId.m_PublishedFileId -ne $ItemId -or
            $item.m_nConsumerAppID.m_AppId -ne 457140 -or
            $item.m_eFileType -ne [Steamworks.EWorkshopFileType]::k_EWorkshopFileTypeCommunity -or
            $item.m_ulSteamIDOwner -ne [Steamworks.SteamUser]::GetSteamID().m_SteamID) {
            throw "无法确认 $ItemId 是当前账号拥有的《缺氧》工坊模组。"
        }
        Write-Host "工坊条目 $ItemId $($item.m_rgchTitle)"
    }
    finally {
        $null = [Steamworks.SteamUGC]::ReleaseQueryUGCRequest($query)
    }
}

function New-SteamItem {
    $call = [Steamworks.SteamUGC]::CreateItem(
        [Steamworks.AppId_t]::new(457140), [Steamworks.EWorkshopFileType]::k_EWorkshopFileTypeCommunity)
    $result = Wait-SteamResult $call ([Steamworks.CreateItemResult_t])
    if (!$result.m_nPublishedFileId.m_PublishedFileId) { throw 'Steam 未返回条目 ID。' }
    return $result
}

function Submit-SteamUpdate([uint64]$ItemId, [hashtable]$Changes, [bool]$FirstUpload, [bool]$Public) {
    $handle = [Steamworks.SteamUGC]::StartItemUpdate(
        [Steamworks.AppId_t]::new(457140), [Steamworks.PublishedFileId_t]::new($ItemId))
    if ($handle -eq [Steamworks.UGCUpdateHandle_t]::Invalid) { throw "无法更新 $ItemId。" }
    if ($FirstUpload) {
        $Changes.Visibility = if ($Public) {
            [Steamworks.ERemoteStoragePublishedFileVisibility]::k_ERemoteStoragePublishedFileVisibilityPublic
        }
        else {
            [Steamworks.ERemoteStoragePublishedFileVisibility]::k_ERemoteStoragePublishedFileVisibilityPrivate
        }
    }
    foreach ($field in $Changes.Keys) {
        $method = "SetItem$field"
        if (![Steamworks.SteamUGC]::$method($handle, $Changes[$field])) {
            throw "Steam $method 失败，条目 $ItemId 未提交。"
        }
    }
    $call = [Steamworks.SteamUGC]::SubmitItemUpdate($handle, $null)
    $result = Wait-SteamResult $call ([Steamworks.SubmitItemUpdateResult_t])
    if ($result.m_nPublishedFileId.m_PublishedFileId -ne $ItemId) {
        throw "Steam 返回的更新 ID 与 $ItemId 不符，请检查工坊页面。"
    }
    return $result
}
