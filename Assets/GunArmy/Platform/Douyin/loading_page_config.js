module.exports = function (scaleMode) {
  return {
    disableLoadingPage: false,
    hideAfterCallmain: true,
    loadingPageConfig: {
      designWidth: 720,
      designHeight: 1560,
      scaleMode: scaleMode.noBorder,
      textConfig: {
        firstStartText: '首次加载请耐心等待', downloadingText: ['正在加载资源'], compilingText: '编译中',
        initText: '初始化中', completeText: '准备就绪', textDuration: 1500,
        style: { bottom: 390, width: 500, height: 32, fontSize: 26, color: '#f6df9c' }
      },
      barConfig: {
        // Align the SDK progress bar with the slot in the 720 × 1560 background.
        style: { width: 474, height: 20, padding: 2, bottom: 335, backgroundColor: '#efc16b' }
      },
      iconConfig: { visible: false },
      materialConfig: { backgroundImage: 'images/loading_weapon_throwing.jpg' }
    }
  };
};
