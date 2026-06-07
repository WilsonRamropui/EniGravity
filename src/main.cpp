#include "profile_manager.h"
#include <iostream>
#include <string>
#include <vector>
#include <windows.h>
#include <filesystem>

void printUsage() {
    std::wcout << L"EniGravity - Lightning Fast Profile Manager" << std::endl;
    std::wcout << L"Usage: enigravity <command> [args]" << std::endl;
    std::wcout << L"\nCommands:" << std::endl;
    std::wcout << L"  new <name> [--shared]   Create a new profile" << std::endl;
    std::wcout << L"  run <name>              Launch a profile" << std::endl;
}

std::wstring getAppData() {
    wchar_t* appData = nullptr;
    size_t len = 0;
    _wdupenv_s(&appData, &len, L"APPDATA");
    if (appData) {
        std::wstring path(appData);
        free(appData);
        return path;
    }
    return L"";
}

std::wstring findAntigravity() {
    // Try to find the IDE executable
    std::wstring localAppData;
    wchar_t* buf = nullptr;
    size_t len = 0;
    _wdupenv_s(&buf, &len, L"LOCALAPPDATA");
    if (buf) {
        localAppData = buf;
        free(buf);
        std::wstring path = localAppData + L"\\Programs\\Antigravity\\Antigravity.exe";
        if (std::filesystem::exists(path)) {
            return path;
        }
    }
    
    std::wstring programFiles;
    _wdupenv_s(&buf, &len, L"PROGRAMFILES");
    if (buf) {
        programFiles = buf;
        free(buf);
        std::wstring path = programFiles + L"\\Antigravity\\Antigravity.exe";
        if (std::filesystem::exists(path)) {
            return path;
        }
    }
    
    // We can just rely on the path if it's there, but for this PoC:
    return L"antigravity.exe"; 
}

int wmain(int argc, wchar_t* argv[]) {
    if (argc < 2) {
        printUsage();
        return 1;
    }

    std::wstring cmd = argv[1];
    
    // Default base directory
    std::wstring baseDir = getAppData() + L"\\EniGravityProfiles";
    EniGravity::ProfileManager manager(baseDir);

    if (cmd == L"new") {
        if (argc < 3) {
            std::wcerr << L"[!] Profile name required." << std::endl;
            return 1;
        }
        std::wstring name = argv[2];
        bool shared = (argc > 3 && std::wstring(argv[3]) == L"--shared");
        
        if (!manager.createProfile(name, shared)) {
            return 1;
        }
    } else if (cmd == L"run") {
        if (argc < 3) {
            std::wcerr << L"[!] Profile name required." << std::endl;
            return 1;
        }
        std::wstring name = argv[2];
        
        std::wstring exePath = findAntigravity();
        
        if (!manager.launchProfile(name, exePath)) {
            return 1;
        }
    } else {
        std::wcerr << L"[!] Unknown command: " << cmd << std::endl;
        printUsage();
        return 1;
    }

    return 0;
}
