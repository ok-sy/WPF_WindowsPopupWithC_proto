package reference.wpf;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.web.servlet.MockMvc;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.*;

/** 경로 설정(2026-11-30): reference.*-path를 바꾸면 컨트롤러·토큰 필터가 같은 경로를 쓰고 기본 경로는 응답하지 않는다. */
@SpringBootTest(properties = {
    "reference.query-path=/p/api/closed/popup/next",
    "reference.result-path=/p/api/closed/popup/result",
    "reference.login-path=/p/api/closed/login"})
@AutoConfigureMockMvc
class ReferencePathConfigTest {
    @Autowired MockMvc mvc;
    static final String AUTH = "Bearer reference-local-only";

    @Test void configuredPathsServeAndDefaultPathsDoNot() throws Exception {
        mvc.perform(post("/p/api/closed/login").contentType("application/json").content("{}"))
            .andExpect(status().isOk()).andExpect(jsonPath("$.accessToken").value("reference-local-only"));
        mvc.perform(post("/p/api/closed/popup/next").header("Authorization", AUTH).contentType("application/json").content("{}"))
            .andExpect(status().isOk()).andExpect(jsonPath("$.popup.popupId").value("REF-TEXT-001"));
        // 토큰 필터도 설정 경로를 본다: 토큰 없이 깨진 본문이면 400이 아니라 401
        mvc.perform(post("/p/api/closed/popup/result").contentType("application/json").content("{"))
            .andExpect(status().isUnauthorized());
        mvc.perform(post("/p/api/wpf/popups").header("Authorization", AUTH).contentType("application/json").content("{}"))
            .andExpect(status().isNotFound());
    }
}
