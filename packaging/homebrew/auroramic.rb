cask "auroramic" do
  version "1.0.0"
  sha256 "REPLACE_WITH_SHA256_OF_OSX_ARM64_PORTABLE_ZIP"

  url "https://github.com/DeltaBitsSystem/AuroraMic/releases/download/v#{version}/AuroraMic-osx-arm64-Portable.zip",
      verified: "github.com/DeltaBitsSystem/AuroraMic/"
  name "AuroraMic"
  desc "Wireless microphone server for your phone"
  homepage "https://github.com/DeltaBitsSystem/AuroraMic"

  depends_on macos: ">= :monterey"
  depends_on arch: :arm64

  app "AuroraMic.app"

  zap trash: [
    "~/Library/Application Support/AuroraMic",
  ]
end
