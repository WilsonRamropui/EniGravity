#pragma once
#include <string>
#include <vector>

namespace EniGravity {

class ProfileManager {
public:
    ProfileManager(const std::wstring& baseDir);
    
    bool createProfile(const std::wstring& profileName, bool shared);
    bool launchProfile(const std::wstring& profileName, const std::wstring& antigravityPath);

private:
    std::wstring m_baseDir;
    
    bool createJunction(const std::wstring& link, const std::wstring& target);
    std::wstring getSystemExtensionsDir();
    std::wstring getSystemDataDir();
};

} // namespace EniGravity
