#include "profile_manager.h"
#include <windows.h>
#include <iostream>
#include <filesystem>

namespace fs = std::filesystem;

namespace EniGravity {

ProfileManager::ProfileManager(const std::wstring& baseDir) : m_baseDir(baseDir) {
    if (!fs::exists(m_baseDir)) {
        fs::create_directories(m_baseDir);
    }
}

std::wstring ProfileManager::getSystemExtensionsDir() {
    wchar_t* userProfile = nullptr;
    size_t len = 0;
    _wdupenv_s(&userProfile, &len, L"USERPROFILE");
    if (userProfile) {
        std::wstring path = std::wstring(userProfile) + L"\\.antigravity\\extensions";
        free(userProfile);
        return path;
    }
    return L"";
}

std::wstring ProfileManager::getSystemDataDir() {
    wchar_t* appData = nullptr;
    size_t len = 0;
    _wdupenv_s(&appData, &len, L"APPDATA");
    if (appData) {
        std::wstring path = std::wstring(appData) + L"\\Antigravity";
        free(appData);
        return path;
    }
    return L"";
}

bool ProfileManager::createJunction(const std::wstring& link, const std::wstring& target) {
    // Uses native Windows CreateSymbolicLink (requires developer mode or admin for symlinks, 
    // but directory junctions don't require admin, just mklink /j)
    // A quick hack for directory junctions using mklink via cmd
    std::wstring cmd = L"cmd.exe /c mklink /J \"" + link + L"\" \"" + target + L"\"";
    
    STARTUPINFOW si = { sizeof(si) };
    PROCESS_INFORMATION pi;
    si.dwFlags = STARTF_USESHOWWINDOW;
    si.wShowWindow = SW_HIDE;
    
    if (CreateProcessW(NULL, &cmd[0], NULL, NULL, FALSE, CREATE_NO_WINDOW, NULL, NULL, &si, &pi)) {
        WaitForSingleObject(pi.hProcess, INFINITE);
        CloseHandle(pi.hProcess);
        CloseHandle(pi.hThread);
        return true;
    }
    return false;
}

bool ProfileManager::createProfile(const std::wstring& profileName, bool shared) {
    fs::path profilePath = fs::path(m_baseDir) / profileName;
    
    if (fs::exists(profilePath)) {
        std::wcerr << L"[!] Profile already exists: " << profileName << std::endl;
        return false;
    }
    
    fs::create_directories(profilePath);
    fs::create_directories(profilePath / L"AppData" / L"Roaming" / L"Antigravity" / L"User");
    fs::create_directories(profilePath / L"AppData" / L"Local");
    
    if (shared) {
        std::wcout << L"[*] Creating shared profile (linking extensions and settings)..." << std::endl;
        
        // Link extensions
        std::wstring sysExt = getSystemExtensionsDir();
        if (!sysExt.empty() && fs::exists(sysExt)) {
            fs::create_directories(profilePath / L".antigravity");
            createJunction(profilePath / L".antigravity" / L"extensions", sysExt);
        }
        
        // Copy base settings to keep sync
        std::wstring sysData = getSystemDataDir();
        if (!sysData.empty() && fs::exists(sysData / fs::path(L"User") / L"settings.json")) {
            fs::copy_file(sysData / fs::path(L"User") / L"settings.json", 
                          profilePath / L"AppData" / L"Roaming" / L"Antigravity" / L"User" / L"settings.json", 
                          fs::copy_options::overwrite_existing);
        }
    } else {
        std::wcout << L"[*] Creating fully isolated profile..." << std::endl;
        fs::create_directories(profilePath / L".antigravity" / L"extensions");
    }
    
    std::wcout << L"[+] Profile created successfully: " << profileName << std::endl;
    return true;
}

bool ProfileManager::launchProfile(const std::wstring& profileName, const std::wstring& antigravityPath) {
    fs::path profilePath = fs::path(m_baseDir) / profileName;
    
    if (!fs::exists(profilePath)) {
        std::wcerr << L"[!] Profile does not exist: " << profileName << std::endl;
        return false;
    }
    
    if (!fs::exists(antigravityPath)) {
        std::wcerr << L"[!] Antigravity not found at: " << antigravityPath << std::endl;
        return false;
    }

    std::wcout << L"[*] Preparing environment for profile: " << profileName << std::endl;
    
    // Set custom environment variables for the current process
    // They will be inherited by the child process (the IDE)
    _wputenv_s(L"USERPROFILE", profilePath.c_str());
    _wputenv_s(L"APPDATA", (profilePath / L"AppData" / L"Roaming").c_str());
    _wputenv_s(L"LOCALAPPDATA", (profilePath / L"AppData" / L"Local").c_str());
    
    std::wcout << L"[*] Launching IDE..." << std::endl;
    
    STARTUPINFOW si;
    PROCESS_INFORMATION pi;
    ZeroMemory(&si, sizeof(si));
    si.cb = sizeof(si);
    ZeroMemory(&pi, sizeof(pi));

    // Launch Antigravity
    std::wstring cmd = L"\"" + antigravityPath + L"\"";
    if (!CreateProcessW(NULL, &cmd[0], NULL, NULL, FALSE, 0, NULL, NULL, &si, &pi)) {
        std::wcerr << L"[!] Failed to launch IDE. Error: " << GetLastError() << std::endl;
        return false;
    }

    std::wcout << L"[+] Profile launched!" << std::endl;

    CloseHandle(pi.hProcess);
    CloseHandle(pi.hThread);

    return true;
}

} // namespace EniGravity
