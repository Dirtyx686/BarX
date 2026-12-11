/* Native DRM/uinput bridge for BarX Linux. Uses the kernel's appletbdrm
 * interface, never the main display. No Windows driver is installed. */
#include <drm/drm.h>
#include <drm/drm_mode.h>
#include <linux/uinput.h>
#include <sys/ioctl.h>
#include <sys/mman.h>
#include <sys/time.h>
#include <fcntl.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#include <errno.h>

typedef struct { int fd; uint32_t fb,handle,width,height,pitch; size_t size; uint8_t *map; } Bar;
static char last_error[256];
const char *bar_error(void) { return last_error; }
static int fail(const char *text) { snprintf(last_error,sizeof(last_error),"%s: %s",text,strerror(errno)); return -1; }
void bar_close(Bar *b) {
    if (!b) return;
    if (b->map && b->map!=MAP_FAILED) munmap(b->map,b->size);
    if (b->fb) ioctl(b->fd,DRM_IOCTL_MODE_RMFB,&b->fb);
    if (b->handle) { struct drm_mode_destroy_dumb d={.handle=b->handle}; ioctl(b->fd,DRM_IOCTL_MODE_DESTROY_DUMB,&d); }
    if (b->fd>=0) close(b->fd);
    free(b);
}
Bar *bar_open(const char *path) {
    Bar *b=calloc(1,sizeof(*b)); if (!b) return NULL;
    b->fd=open(path,O_RDWR|O_CLOEXEC);
    if (b->fd<0) { fail("Touch-Bar-Gerät öffnen"); bar_close(b); return NULL; }
    struct drm_mode_card_res res={0};
    if (ioctl(b->fd,DRM_IOCTL_MODE_GETRESOURCES,&res)<0 || res.count_connectors>32 || res.count_crtcs>32 || !res.count_connectors || !res.count_crtcs) goto error;
    uint32_t connectors[32]={0},crtcs[32]={0};
    res.connector_id_ptr=(uintptr_t)connectors; res.crtc_id_ptr=(uintptr_t)crtcs;
    /* GETRESOURCES copies every array whose count is nonzero. We only need
     * connector/CRTC IDs; the first pass also returned encoder/FB counts, but
     * those pointers are intentionally absent in the second pass. */
    res.count_encoders=0; res.count_fbs=0;
    if (ioctl(b->fd,DRM_IOCTL_MODE_GETRESOURCES,&res)<0) goto error;
    struct drm_mode_modeinfo selected={0}; uint32_t connector=0;
    for (unsigned i=0;i<res.count_connectors;i++) {
        struct drm_mode_get_connector con={.connector_id=connectors[i]};
        if (ioctl(b->fd,DRM_IOCTL_MODE_GETCONNECTOR,&con)<0 || con.count_modes>64 || !con.count_modes) continue;
        struct drm_mode_modeinfo modes[64];
        con.modes_ptr=(uintptr_t)modes; con.count_props=0; con.count_encoders=0;
        if (ioctl(b->fd,DRM_IOCTL_MODE_GETCONNECTOR,&con)<0) continue;
        if (con.connection!=1) continue;
        for (unsigned j=0;j<con.count_modes;j++) {
            if (modes[j].hdisplay==60 && (modes[j].vdisplay==2170 || modes[j].vdisplay==2008)) { selected=modes[j]; connector=con.connector_id; break; }
        }
        if (connector) break;
    }
    if (!connector) { errno=ENODEV; goto error; }
    if (ioctl(b->fd,DRM_IOCTL_SET_MASTER,0)<0) goto error;
    struct drm_mode_create_dumb dumb={.width=64,.height=selected.vdisplay,.bpp=32};
    if (ioctl(b->fd,DRM_IOCTL_MODE_CREATE_DUMB,&dumb)<0) goto error;
    b->handle=dumb.handle; b->pitch=dumb.pitch; b->size=dumb.size;
    b->width=selected.vdisplay; b->height=60;
    struct drm_mode_fb_cmd fb={.width=64,.height=b->width,.pitch=dumb.pitch,.bpp=32,.depth=24,.handle=dumb.handle};
    if (ioctl(b->fd,DRM_IOCTL_MODE_ADDFB,&fb)<0) goto error;
    b->fb=fb.fb_id;
    struct drm_mode_map_dumb m={.handle=dumb.handle};
    if (ioctl(b->fd,DRM_IOCTL_MODE_MAP_DUMB,&m)<0) goto error;
    b->map=mmap(NULL,b->size,PROT_READ|PROT_WRITE,MAP_SHARED,b->fd,m.offset);
    if (b->map==MAP_FAILED) goto error;
    struct drm_mode_crtc crtc={.set_connectors_ptr=(uintptr_t)&connector,.count_connectors=1,.crtc_id=crtcs[0],.fb_id=b->fb,.mode_valid=1,.mode=selected};
    if (ioctl(b->fd,DRM_IOCTL_MODE_SETCRTC,&crtc)<0) goto error;
    return b;
error:
    fail("DRM-Touch-Bar starten"); bar_close(b); return NULL;
}
int bar_width(Bar *b) { return b ? (int)b->width : 0; }
int bar_present(Bar *b,const uint8_t *src,int width,int height,int stride) {
    if (!b || !src || width<2 || height!=60 || stride<width*4) { errno=EINVAL; return fail("Bildformat"); }
    for (uint32_t x=0;x<b->width;x++) {
        uint32_t sx=x*(width-1)/(b->width-1);
        for (uint32_t y=0;y<60;y++) {
            const uint8_t *s=src+y*stride+sx*4;
            uint8_t *d=b->map+x*b->pitch+(59-y)*4;
            memcpy(d,s,4);
        }
    }
    struct drm_clip_rect clip={.x1=0,.y1=0,.x2=60,.y2=b->width};
    struct drm_mode_fb_dirty_cmd dirty={.fb_id=b->fb,.num_clips=1,.clips_ptr=(uintptr_t)&clip};
    if (ioctl(b->fd,DRM_IOCTL_MODE_DIRTYFB,&dirty)<0) return fail("Touch-Bar-Bild übertragen");
    return 0;
}
int keys_open(void) {
    int fd=open("/dev/uinput",O_WRONLY|O_NONBLOCK|O_CLOEXEC);
    if (fd<0) return fail("Virtuelle Tastatur öffnen");
    if (ioctl(fd,UI_SET_EVBIT,EV_KEY)<0) goto error;
    if (ioctl(fd,UI_SET_EVBIT,EV_REL)<0 || ioctl(fd,UI_SET_RELBIT,REL_WHEEL)<0 || ioctl(fd,UI_SET_RELBIT,REL_HWHEEL)<0) goto error;
    for (int k=1;k<=KEY_MAX;k++) if (ioctl(fd,UI_SET_KEYBIT,k)<0) goto error;
    struct uinput_setup setup={0};
    setup.id.bustype=BUS_VIRTUAL; setup.id.vendor=0x05ac; setup.id.product=0xbaba;
    snprintf(setup.name,sizeof(setup.name),"BarX Linux keyboard");
    if (ioctl(fd,UI_DEV_SETUP,&setup)<0 || ioctl(fd,UI_DEV_CREATE)<0) goto error;
    return fd;
error: fail("Virtuelle Tastatur anlegen"); close(fd); return -1;
}
int keys_event(int fd,int code,int value) {
    if (fd<0 || code<1 || code>KEY_MAX) { errno=EINVAL; return fail("Tastencode"); }
    struct input_event ev[2]={0};
    ev[0].type=EV_KEY; ev[0].code=code; ev[0].value=value;
    return write(fd,ev,sizeof(ev))==(ssize_t)sizeof(ev) ? 0 : fail("Tastaturereignis");
}
int keys_wheel(int fd,int horizontal,int steps) {
    struct input_event ev[2]={0};
    ev[0].type=EV_REL; ev[0].code=horizontal ? REL_HWHEEL : REL_WHEEL; ev[0].value=steps;
    return write(fd,ev,sizeof(ev))==(ssize_t)sizeof(ev) ? 0 : fail("Scrollereignis");
}
void keys_close(int fd) { if (fd>=0) { ioctl(fd,UI_DEV_DESTROY); close(fd); } }
