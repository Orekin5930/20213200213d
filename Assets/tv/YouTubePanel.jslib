mergeInto(LibraryManager.library, {
    ShowExhibitYouTube: function (videoId) {
        var id = UTF8ToString(videoId);
        if (!/^[A-Za-z0-9_-]{11}$/.test(id) || Module.exhibitYouTube) return;

        var player = document.createElement('div');
        player.style.cssText = 'position:fixed;z-index:10000;display:none;flex-direction:column;background:#111;color:white';

        var frame = document.createElement('iframe');
        frame.title = 'YouTube video';
        frame.style.cssText = 'border:0;width:100%;flex:1;min-height:0';
        frame.referrerPolicy = 'strict-origin-when-cross-origin';
        frame.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
        frame.allowFullscreen = true;
        frame.src = 'https://www.youtube.com/embed/' + id + '?autoplay=1&mute=1&playsinline=1';
        player.appendChild(frame);

        var actions = document.createElement('div');
        actions.style.cssText = 'display:flex;align-items:center;justify-content:space-between;gap:8px;padding:4px 8px;font:14px sans-serif';

        var link = document.createElement('a');
        link.href = 'https://www.youtube.com/watch?v=' + id;
        link.target = '_blank';
        link.rel = 'noopener';
        link.style.color = 'white';
        link.textContent = 'YouTube에서 보기';
        actions.appendChild(link);

        var close = document.createElement('button');
        close.type = 'button';
        close.textContent = '영상 닫기';
        close.onclick = function () {
            player.remove();
            Module.exhibitYouTube = null;
            Module.canvas.focus();
        };
        actions.appendChild(close);
        player.appendChild(actions);

        Module.exhibitYouTube = player;
        document.body.appendChild(player);
    },

    PositionExhibitYouTube: function (x, y, width, height) {
        var player = Module.exhibitYouTube;
        if (!player) return;

        var fullscreen = document.fullscreenElement;
        var parent = fullscreen && fullscreen !== Module.canvas ? fullscreen : document.body;
        if (player.parentNode !== parent) parent.appendChild(player);

        var bounds = Module.canvas.getBoundingClientRect();
        player.style.left = (bounds.left + x * bounds.width) + 'px';
        player.style.top = (bounds.top + y * bounds.height) + 'px';
        player.style.width = (width * bounds.width) + 'px';
        player.style.height = (height * bounds.height) + 'px';
        player.style.display = 'flex';
    },

    HideExhibitYouTube: function () {
        var player = Module.exhibitYouTube;
        if (!player) return;
        player.remove();
        Module.exhibitYouTube = null;
        Module.canvas.focus();
    }
});
