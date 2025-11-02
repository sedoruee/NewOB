// HttpCommandServer.cs
using NewOB.Pages; // 确保引用 HomePage 所在的命名空间
using System;

namespace NewOB
{
    // 这是一个占位符类，请用你自己的实现替换它
    public class HttpCommandServer
    {
        private readonly HomePage _homePage;

        public HttpCommandServer(HomePage homePage)
        {
            _homePage = homePage;
            Console.WriteLine("[HttpCommandServer] 服务器已初始化。");
        }

        public void Start()
        {
            // 在这里添加启动服务器的逻辑
            Console.WriteLine("[HttpCommandServer] 服务器已启动。");
        }

        public void Stop()
        {
            // 在这里添加停止服务器的逻辑
            Console.WriteLine("[HttpCommandServer] 服务器已停止。");
        }
    }
}