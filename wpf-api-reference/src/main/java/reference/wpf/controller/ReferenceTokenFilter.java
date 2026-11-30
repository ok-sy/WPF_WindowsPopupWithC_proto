package reference.wpf.controller;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;
import java.io.IOException;

/**
 * 실제 인증이 아닌 고정 테스트 토큰. 인증 실패는 본문 역직렬화보다 먼저 응답.
 * 모든 응답(401·400 포함)에 X-Reference-Server 헤더를 붙여 WPF API Demo가 참고 서버 연결을 알아보게 한다
 * (Demo는 이 헤더를 받은 연결에서만 '장애 주입' 칸을 보여 준다. 실제 계약 헤더 아님, 2026-11-30).
 */
@Component
public class ReferenceTokenFilter extends OncePerRequestFilter {
    public static final String SERVER_HEADER = "X-Reference-Server";
    public static final String SERVER_NAME = "wpf-api-reference";
    private final String queryPath, resultPath;

    /* 토큰 검사 대상은 컨트롤러와 같은 설정 경로(reference.query-path·result-path). */
    public ReferenceTokenFilter(@Value("${reference.query-path:/p/api/wpf/popups}") String queryPath,
                                @Value("${reference.result-path:/p/api/wpf/popups/results}") String resultPath) {
        this.queryPath = queryPath;
        this.resultPath = resultPath;
    }

    @Override
    protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response, FilterChain chain)
            throws ServletException, IOException {
        response.setHeader(SERVER_HEADER, SERVER_NAME);
        // 서블릿 경로는 MockMvc 등에서 비어 있을 수 있어 요청 URI에서 컨텍스트 경로를 뺀 값으로 비교한다.
        String path = request.getRequestURI().substring(request.getContextPath().length());
        if ("POST".equals(request.getMethod()) &&
                (queryPath.equals(path) || resultPath.equals(path)) &&
                !("Bearer " + ReferenceController.TOKEN).equals(request.getHeader("Authorization"))) {
            response.setStatus(HttpServletResponse.SC_UNAUTHORIZED);
            return;
        }
        chain.doFilter(request, response);
    }
}
