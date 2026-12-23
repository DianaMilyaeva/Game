#include <cstdint>
struct CharacterStats
{
    std::int32_t health = 100;
    std::int32_t attack = 10;
    std::int32_t defense = 5;
    std::int32_t level = 1;
};

static_assert(sizeof(CharacterStats) == 16);

extern "C" __declspec(dllexport) std::int32_t __cdecl CreateCharacter(CharacterStats* result) noexcept
{
    if (result == nullptr)
        return 0;

    *result = CharacterStats{};
    return 1;
}

extern "C" __declspec(dllexport) std::int32_t __cdecl CalculateDamage(
    std::int32_t attack, std::int32_t defense) noexcept
{
    return attack > defense ? attack - defense : 1;
}
