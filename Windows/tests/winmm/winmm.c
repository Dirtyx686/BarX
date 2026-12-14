/* Only loaded by the Linux/Mono regression runner, from its temporary directory. */
#include <stdint.h>
#include <string.h>

struct output_caps {
    uint16_t manufacturer, product;
    uint32_t version;
    uint16_t name[32], technology, voices, notes, channels;
    uint32_t support;
};

static const char *names[] = {"Microsoft GS Wavetable Synth", "BarX In", "BarX Out", "Studio Cable"};
static const unsigned int count = sizeof(names) / sizeof(names[0]);
static int selected = -1, fail_next, used;
static uint32_t messages[128];

int fixture_port(void) { return selected; }
int fixture_count(void) { return used; }
uint32_t fixture_message(int index) { return messages[index]; }
void fixture_clear(void) { used = 0; }
void fixture_fail_next(void) { fail_next = 1; }

unsigned int midiOutGetNumDevs(void) { return count; }

int midiOutGetDevCapsW(uintptr_t id, struct output_caps *caps, unsigned int size)
{
    if (id >= count || size != sizeof(*caps)) return 11;
    memset(caps, 0, size);
    for (size_t i = 0; names[id][i] != '\0'; ++i) caps->name[i] = names[id][i];
    caps->technology = id == 0 ? 7 : 1;
    return 0;
}

int midiOutOpen(void **handle, uintptr_t id, uintptr_t callback, uintptr_t instance, unsigned int flags)
{
    (void)callback; (void)instance; (void)flags;
    if (id >= count || selected != -1) return 4;
    selected = (int)id;
    *handle = (void *)(id + 1);
    return 0;
}

int midiOutShortMsg(void *handle, uint32_t message)
{
    if ((int)(uintptr_t)handle != selected + 1 || selected < 0 || fail_next) {
        fail_next = 0;
        return 5;
    }
    if (used == (int)(sizeof(messages) / sizeof(messages[0]))) return 1;
    messages[used++] = message;
    return 0;
}

int midiOutClose(void *handle)
{
    if ((int)(uintptr_t)handle != selected + 1) return 5;
    selected = -1;
    return 0;
}

int midiOutReset(void *handle) { (void)handle; return 0; }
int midiOutGetErrorTextW(unsigned int code, uint16_t *text, unsigned int length)
{
    (void)code;
    if (length) text[0] = 0;
    return 0;
}
unsigned int midiInGetNumDevs(void) { return 0; }
unsigned int timeEndPeriod(unsigned int period) { (void)period; return 0; }
